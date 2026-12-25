using AshkanPayroll.Api;
using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AshkanPayroll.Api.Controllers;

[ApiController, Authorize, Route("api/v1/reports")]
public sealed class ReportsController(PayrollDbContext db) : ControllerBase
{
    [HttpGet("payroll-detail"), Authorize(Roles = "SystemAdmin,HR,Payroll,Viewer")]
    public async Task<IActionResult> PayrollDetail([FromQuery] int year, [FromQuery] int month,
        [FromQuery] string? currency, CancellationToken ct)
    {
        if (year < 2000 || year > 2200 || month is < 1 or > 12) return BadRequest(new { message = "Invalid reporting period." });
        var scoped = await DepartmentScope.ApplyAsync(db.Employees.AsNoTracking(), User, db, ct);
        var employeeIds = scoped.Select(x => x.Id);
        var query = db.PayrollLines.AsNoTracking()
            .Where(x => x.PayrollRun!.Year == year && x.PayrollRun.Month == month && employeeIds.Contains(x.EmployeeId));
        if (!string.IsNullOrWhiteSpace(currency)) query = query.Where(x => x.Currency == currency.Trim().ToUpperInvariant());
        var rows = await query.Join(db.Employees.AsNoTracking(), line => line.EmployeeId, employee => employee.Id,
            (line, employee) => new {
                employee.Id, employee.EmployeeNumber, EmployeeName = employee.FirstName + " " + employee.LastName,
                employee.Department, line.Currency, line.BaseSalary, line.Earnings, line.GrossPay, line.TaxableIncome,
                line.IncomeTax, line.EmployeeInsurance, line.EmployerInsurance, line.Deductions, line.NetPay,
                Items = line.Items.Select(i => new { i.ComponentCode, i.ComponentName, Kind = i.Kind.ToString(), i.Amount, i.IsTaxable }).ToList()
            }).OrderBy(x => x.Department).ThenBy(x => x.EmployeeNumber).ToListAsync(ct);
        return Ok(new { year, month, currency = currency?.Trim().ToUpperInvariant(), generatedAtUtc = DateTime.UtcNow,
            employeeCount = rows.Count, totalGross = rows.Sum(x => x.GrossPay), totalDeductions = rows.Sum(x => x.Deductions),
            totalNet = rows.Sum(x => x.NetPay), totalIncomeTax = rows.Sum(x => x.IncomeTax),
            totalEmployeeInsurance = rows.Sum(x => x.EmployeeInsurance), totalEmployerInsurance = rows.Sum(x => x.EmployerInsurance),
            departments = rows.GroupBy(x => x.Department).Select(g => new { department = g.Key, employees = g.Count(), gross = g.Sum(x => x.GrossPay), net = g.Sum(x => x.NetPay) }).ToList(),
            rows });
    }

    [HttpGet("workforce"), Authorize(Roles = "SystemAdmin,HR,Payroll,Viewer")]
    public async Task<IActionResult> Workforce([FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken ct)
    {
        if (from == default || to < from || to.DayNumber - from.DayNumber > 366) return BadRequest(new { message = "Date range must be between 1 and 367 days." });
        var scoped = await DepartmentScope.ApplyAsync(db.Employees.AsNoTracking(), User, db, ct);
        var ids = scoped.Select(x => x.Id);
        var attendanceRows = await db.AttendanceRecords.AsNoTracking().Where(x => ids.Contains(x.EmployeeId) && x.WorkDate >= from && x.WorkDate <= to)
            .Select(x => new { x.Status, x.CheckIn, x.CheckOut, x.BreakMinutes }).ToListAsync(ct);
        var attendance = attendanceRows.GroupBy(x => x.Status).Select(g => new { status = g.Key.ToString(), records = g.Count(),
            workedMinutes = g.Sum(x => x.CheckIn.HasValue && x.CheckOut.HasValue ? Math.Max(0, (int)(x.CheckOut.Value.ToTimeSpan() - x.CheckIn.Value.ToTimeSpan()).TotalMinutes - x.BreakMinutes) : 0) }).ToList();
        var leave = await db.LeaveRequests.AsNoTracking().Where(x => ids.Contains(x.EmployeeId) && x.StartDate <= to && x.EndDate >= from)
            .GroupBy(x => new { x.Type, x.Status }).Select(g => new { type = g.Key.Type.ToString(), status = g.Key.Status.ToString(), requests = g.Count(), days = g.Sum(x => x.RequestedDays) }).ToListAsync(ct);
        return Ok(new { from, to, attendance, leave });
    }
    [HttpGet("accounting-journal"), Authorize(Roles = "SystemAdmin,Payroll")]
    public async Task<IActionResult> AccountingJournal([FromQuery] int year, [FromQuery] int month,
        [FromQuery] string? currency, CancellationToken ct)
    {
        if (year < 2000 || year > 2200 || month is < 1 or > 12)
            return BadRequest(new { message = "Invalid reporting period." });

        var run = await db.PayrollRuns.AsNoTracking()
            .Include(x => x.Lines).ThenInclude(x => x.Employee)
            .FirstOrDefaultAsync(x => x.Year == year && x.Month == month, ct);
        if (run is null) return NotFound(new { message = "Payroll run was not found." });
        if (run.Status is not (AshkanPayroll.Domain.PayrollRunStatus.Approved or AshkanPayroll.Domain.PayrollRunStatus.Paid or AshkanPayroll.Domain.PayrollRunStatus.Closed))
            return Conflict(new { message = "Accounting export is available only for approved, paid or closed payroll runs." });
        if (!string.IsNullOrWhiteSpace(currency) && !string.Equals(run.Currency, currency.Trim(), StringComparison.OrdinalIgnoreCase))
            return Conflict(new { message = "Requested currency does not match the payroll run currency." });

        var scoped = await DepartmentScope.ApplyAsync(db.Employees.AsNoTracking(), User, db, ct);
        var allowedIds = (await scoped.Select(x => x.Id).ToListAsync(ct)).ToHashSet();
        var lines = run.Lines.Where(x => allowedIds.Contains(x.EmployeeId)).OrderBy(x => x.Employee!.Department).ThenBy(x => x.Employee!.EmployeeNumber).ToList();
        if (lines.Count == 0) return NotFound(new { message = "No payroll lines are available in the user's department scope." });

        var rows = new List<string[]>();
        decimal totalDebit = 0m, totalCredit = 0m;
        void Add(string employeeNo, string department, string account, string description, decimal debit, decimal credit)
        {
            if (debit == 0m && credit == 0m) return;
            totalDebit += debit; totalCredit += credit;
            rows.Add([ $"{year}-{month:00}-01", $"PAY-{year}{month:00}", account, description, debit.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), credit.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), run.Currency, employeeNo, department ]);
        }

        foreach (var line in lines)
        {
            var employee = line.Employee!;
            var otherDeductions = Math.Max(0m, line.Deductions - line.IncomeTax - line.EmployeeInsurance);
            Add(employee.EmployeeNumber, employee.Department, "6100-SALARIES", "Gross salary expense", line.GrossPay, 0m);
            Add(employee.EmployeeNumber, employee.Department, "6110-EMPLOYER-INSURANCE", "Employer insurance expense", line.EmployerInsurance, 0m);
            Add(employee.EmployeeNumber, employee.Department, "2100-NET-PAYABLE", "Net salary payable", 0m, line.NetPay);
            Add(employee.EmployeeNumber, employee.Department, "2110-INCOME-TAX-PAYABLE", "Income tax payable", 0m, line.IncomeTax);
            Add(employee.EmployeeNumber, employee.Department, "2120-EMPLOYEE-INSURANCE", "Employee insurance payable", 0m, line.EmployeeInsurance);
            Add(employee.EmployeeNumber, employee.Department, "2130-OTHER-DEDUCTIONS", "Other deductions payable", 0m, otherDeductions);
            Add(employee.EmployeeNumber, employee.Department, "2140-EMPLOYER-INSURANCE", "Employer insurance payable", 0m, line.EmployerInsurance);
        }

        if (Math.Abs(totalDebit - totalCredit) > 0.01m)
            return Conflict(new { message = "The generated journal is not balanced. Review payroll line totals before export.", totalDebit, totalCredit, difference = totalDebit - totalCredit });

        db.AuditLogs.Add(new AshkanPayroll.Domain.AuditLog {
            Actor = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value ?? User.Identity?.Name ?? "unknown",
            Action = "AccountingJournalExported", EntityName = nameof(AshkanPayroll.Domain.PayrollRun), EntityId = run.Id.ToString(),
            Details = $"Accounting journal exported for {year}-{month:00}; employees={lines.Count}; currency={run.Currency}; debit={totalDebit}; credit={totalCredit}.", OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);

        static string Csv(string value)
        {
            var safe = value.Length > 0 && "=+-@\t\r".Contains(value[0]) ? "'" + value : value;
            return "\"" + safe.Replace("\"", "\"\"") + "\"";
        }
        var header = new[] { "PostingDate", "JournalNumber", "AccountCode", "Description", "Debit", "Credit", "Currency", "EmployeeNumber", "Department" };
        var content = "\uFEFF" + string.Join("\r\n", new[] { header }.Concat(rows).Select(r => string.Join(",", r.Select(Csv))));
        var bytes = System.Text.Encoding.UTF8.GetBytes(content);
        return File(bytes, "text/csv; charset=utf-8", $"ashkan-journal-{year}-{month:00}-{run.Currency}.csv");
    }

}
