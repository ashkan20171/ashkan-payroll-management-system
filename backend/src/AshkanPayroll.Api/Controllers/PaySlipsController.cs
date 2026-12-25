using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AshkanPayroll.Domain;
using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AshkanPayroll.Api.Controllers;

[ApiController]
[Route("api/v1/payslips")]
[Authorize]
public sealed class PaySlipsController(PayrollDbContext db, EmailNotificationService emailService) : ControllerBase
{
    public sealed record AcknowledgeRequest(string Status, string? Comment);

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int? year, [FromQuery] int? month, CancellationToken ct)
    {
        var query = db.PaySlipDocuments.AsNoTracking().Include(x => x.PayrollLine)!.ThenInclude(x => x!.Employee)
            .Include(x => x.PayrollLine)!.ThenInclude(x => x!.PayrollRun).AsQueryable();
        if (year.HasValue) query = query.Where(x => x.PayrollLine!.PayrollRun!.Year == year.Value);
        if (month.HasValue) query = query.Where(x => x.PayrollLine!.PayrollRun!.Month == month.Value);
        if (User.IsInRole("SystemAdmin") || User.IsInRole("HR") || User.IsInRole("Payroll") || User.IsInRole("Viewer"))
        {
            var scopedEmployees = await DepartmentScope.ApplyAsync(db.Employees.AsNoTracking(), User, db, ct);
            var employeeIds = scopedEmployees.Select(x => x.Id);
            query = query.Where(x => employeeIds.Contains(x.PayrollLine!.EmployeeId));
        }
        else
        {
            var email = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name;
            if (string.IsNullOrWhiteSpace(email)) return Ok(Array.Empty<object>());
            query = query.Where(x => x.PayrollLine!.Employee!.Email == email);
        }
        var rows = await query.OrderByDescending(x => x.IssuedAtUtc).Select(x => new {
            x.Id, x.DocumentNumber, x.IssuedAtUtc, x.AcknowledgementStatus, x.AcknowledgedAtUtc,
            EmployeeId = x.PayrollLine!.EmployeeId,
            EmployeeNumber = x.PayrollLine.Employee!.EmployeeNumber,
            EmployeeName = x.PayrollLine.Employee.FirstName + " " + x.PayrollLine.Employee.LastName,
            Year = x.PayrollLine.PayrollRun!.Year, Month = x.PayrollLine.PayrollRun.Month,
            x.PayrollLine.Currency, x.PayrollLine.GrossPay, x.PayrollLine.NetPay
        }).Take(500).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpPost("issue/{payrollRunId:guid}")]
    [Authorize(Roles = "SystemAdmin,Payroll")]
    public async Task<IActionResult> Issue(Guid payrollRunId, CancellationToken ct)
    {
        var run = await db.PayrollRuns.Include(x => x.Lines).ThenInclude(x => x.Employee).Include(x => x.Lines).ThenInclude(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == payrollRunId, ct);
        if (run is null) return NotFound();
        if (run.Status is not (PayrollRunStatus.Approved or PayrollRunStatus.Paid or PayrollRunStatus.Closed))
            return Conflict(new { message = "Payslips can only be issued for approved, paid or closed payroll runs." });

        var existing = await db.PaySlipDocuments.Where(x => x.PayrollLine!.PayrollRunId == payrollRunId)
            .Select(x => x.PayrollLineId).ToListAsync(ct);
        var actor = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ? userId : (Guid?)null;
        var created = 0;
        foreach (var line in run.Lines.Where(x => !existing.Contains(x.Id)))
        {
            var itemSnapshot = string.Join(";", line.Items.OrderBy(i => i.ComponentCode).Select(i => $"{i.ComponentCode}:{i.ComponentName}:{i.Kind}:{i.Amount}:{i.IsTaxable}"));
            var canonical = $"{line.Id:N}|{line.EmployeeId:N}|{run.Year}|{run.Month}|{line.BaseSalary}|{line.Earnings}|{line.Deductions}|{line.GrossPay}|{line.TaxableIncome}|{line.IncomeTax}|{line.EmployeeInsurance}|{line.EmployerInsurance}|{line.NetPay}|{line.Currency}|{itemSnapshot}";
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
            var documentNumber = $"PS-{run.Year}{run.Month:00}-{line.Employee!.EmployeeNumber}-{line.Id.ToString("N")[..8].ToUpperInvariant()}";
            var document = new PaySlipDocument { PayrollLineId = line.Id, DocumentNumber = documentNumber, ContentHash = hash, IssuedByUserId = actor };
            db.PaySlipDocuments.Add(document);
            var employeeUser = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Email == line.Employee.Email, ct);
            if (employeeUser is not null)
                db.EmployeeNotifications.Add(new EmployeeNotification { UserId = employeeUser.Id, Type = "PayslipIssued", Title = "Payslip issued", Message = $"Your payslip for {run.Year}/{run.Month:00} is available.", ReferenceType = "PaySlipDocument", ReferenceId = document.Id });
            created++;
        }
        if (created > 0)
        {
            db.AuditLogs.Add(new AuditLog { Actor = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "system", Action = "PayslipsIssued", EntityName = nameof(PayrollRun), EntityId = payrollRunId.ToString(), Details = $"Issued {created} payslip document(s).", OccurredAtUtc = DateTime.UtcNow });
        }
        await db.SaveChangesAsync(ct);
        return Ok(new { payrollRunId, issued = created, alreadyIssued = existing.Count });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var doc = await db.PaySlipDocuments.AsNoTracking().Include(x => x.PayrollLine)!.ThenInclude(x => x!.Employee)
            .Include(x => x.PayrollLine)!.ThenInclude(x => x!.PayrollRun)
            .Include(x => x.PayrollLine)!.ThenInclude(x => x!.Items)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (doc?.PayrollLine is null) return NotFound();
        if (!await CanReadAsync(doc.PayrollLine.Employee!, ct)) return NotFound();
        var line = doc.PayrollLine;
        return Ok(new {
            doc.Id, doc.DocumentNumber, doc.ContentHash, doc.IssuedAtUtc, doc.AcknowledgementStatus,
            doc.AcknowledgedAtUtc, doc.AcknowledgementComment,
            Employee = new { line.Employee!.EmployeeNumber, line.Employee.FirstName, line.Employee.LastName, line.Employee.Department, line.Employee.JobTitle },
            Period = new { line.PayrollRun!.Year, line.PayrollRun.Month },
            line.Currency, line.BaseSalary, line.Earnings, line.GrossPay, line.TaxableIncome,
            line.IncomeTax, line.EmployeeInsurance, line.EmployerInsurance, line.Deductions, line.NetPay,
            Items = line.Items.Select(i => new { i.ComponentCode, i.ComponentName, i.Kind, i.Amount, i.IsTaxable })
        });
    }

    [HttpPost("{id:guid}/acknowledge")]
    public async Task<IActionResult> Acknowledge(Guid id, AcknowledgeRequest request, CancellationToken ct)
    {
        var doc = await db.PaySlipDocuments.Include(x => x.PayrollLine)!.ThenInclude(x => x!.Employee)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (doc?.PayrollLine?.Employee is null) return NotFound();
        var actorEmail = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(actorEmail) || !string.Equals(actorEmail, doc.PayrollLine.Employee.Email, StringComparison.OrdinalIgnoreCase)) return Forbid();
        if (!string.Equals(request.Status, "Acknowledged", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(request.Status, "Disputed", StringComparison.OrdinalIgnoreCase)) return BadRequest(new { message = "Status must be Acknowledged or Disputed." });
        if (request.Comment?.Length > 1000) return BadRequest(new { message = "Comment is too long." });
        doc.AcknowledgementStatus = request.Status.Equals("Acknowledged", StringComparison.OrdinalIgnoreCase)
            ? PaySlipAcknowledgementStatus.Acknowledged : PaySlipAcknowledgementStatus.Disputed;
        doc.AcknowledgedAtUtc = DateTime.UtcNow;
        doc.AcknowledgementComment = request.Comment?.Trim();
        doc.AcknowledgedBy = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name;
        db.AuditLogs.Add(new AuditLog { Actor = doc.AcknowledgedBy ?? "unknown", Action = "Payslip" + doc.AcknowledgementStatus, EntityName = nameof(PaySlipDocument), EntityId = doc.Id.ToString(), OccurredAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync(ct);
        return Ok(new { doc.Id, doc.AcknowledgementStatus, doc.AcknowledgedAtUtc });
    }

    [HttpPost("{id:guid}/email-notice")]
    public async Task<IActionResult> SendEmailNotice(Guid id, CancellationToken ct)
    {
        var doc = await db.PaySlipDocuments.AsNoTracking().Include(x => x.PayrollLine)!.ThenInclude(x => x!.Employee)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (doc?.PayrollLine?.Employee is null) return NotFound();
        var employee = doc.PayrollLine.Employee;
        if (!await CanReadAsync(employee, ct)) return NotFound();
        if (string.IsNullOrWhiteSpace(employee.Email)) return BadRequest(new { message = "Employee email is not configured." });
        try
        {
            var sent = await emailService.SendPayslipNoticeAsync(employee.Email, employee.FirstName + " " + employee.LastName, doc.DocumentNumber, ct);
            if (!sent) return Conflict(new { message = "Email delivery is not configured. Configure Email settings using environment variables or user-secrets." });
            db.AuditLogs.Add(new AuditLog { Actor = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "employee", Action = "PayslipEmailNoticeSent", EntityName = nameof(PaySlipDocument), EntityId = id.ToString(), OccurredAtUtc = DateTime.UtcNow });
            await db.SaveChangesAsync(ct);
            return Ok(new { sent = true, recipient = MaskEmail(employee.Email) });
        }
        catch (System.Net.Mail.SmtpException) { return StatusCode(502, new { message = "The email provider rejected or could not deliver the message. Check SMTP configuration and server logs." }); }
    }

    private static string MaskEmail(string email)
    {
        var parts = email.Split('@', 2); if (parts.Length != 2) return "***";
        var local = parts[0]; return (local.Length <= 2 ? "**" : local[..2] + "***") + "@" + parts[1];
    }

    private async Task<bool> CanReadAsync(Employee employee, CancellationToken ct)
    {
        if (User.IsInRole("SystemAdmin") || User.IsInRole("HR") || User.IsInRole("Payroll") || User.IsInRole("Viewer"))
            return await DepartmentScope.CanAccessAsync(employee.Id, User, db, ct);
        var email = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name;
        return !string.IsNullOrWhiteSpace(email) && string.Equals(email, employee.Email, StringComparison.OrdinalIgnoreCase);
    }
}
