using AshkanPayroll.Api;
using AshkanPayroll.Domain;
using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AshkanPayroll.Api.Controllers;

[ApiController, Authorize, Route("api/v1/management-dashboard")]
public sealed class ManagementDashboardController(PayrollDbContext db) : ControllerBase
{
    [HttpGet("finance"), Authorize(Roles = "SystemAdmin,Payroll")]
    public async Task<IActionResult> Finance([FromQuery] int? year, CancellationToken ct)
    {
        var selectedYear = year ?? DateTime.UtcNow.Year;
        if (selectedYear is < 2000 or > 2200) return BadRequest(new { message = "Invalid year." });
        var scoped = await DepartmentScope.ApplyAsync(db.Employees.AsNoTracking(), User, db, ct);
        var employeeIds = scoped.Select(x => x.Id);
        var lines = db.PayrollLines.AsNoTracking().Where(x => x.PayrollRun!.Year == selectedYear && employeeIds.Contains(x.EmployeeId)
            && (x.PayrollRun.Status == PayrollRunStatus.Approved || x.PayrollRun.Status == PayrollRunStatus.Paid || x.PayrollRun.Status == PayrollRunStatus.Closed));
        var currencies = await lines.GroupBy(x => x.Currency).Select(g => new {
            currency = g.Key, employees = g.Select(x => x.EmployeeId).Distinct().Count(), gross = g.Sum(x => x.GrossPay),
            net = g.Sum(x => x.NetPay), deductions = g.Sum(x => x.Deductions), employerInsurance = g.Sum(x => x.EmployerInsurance)
        }).ToListAsync(ct);
        var runs = await db.PayrollRuns.AsNoTracking().Where(x => x.Year == selectedYear && x.Lines.Any(line => employeeIds.Contains(line.EmployeeId)))
            .Select(x => new { status = x.Status.ToString(), x.Month, x.Currency, x.EmployeeCount, x.TotalNetPay })
            .OrderBy(x => x.Month).ToListAsync(ct);
        var pendingSteps = await db.PayrollApprovalSteps.AsNoTracking()
            .Where(x => x.Status == PayrollApprovalStatus.Pending && x.PayrollRun!.Year == selectedYear
                && x.PayrollRun.Lines.Any(line => employeeIds.Contains(line.EmployeeId)))
            .GroupBy(x => x.RequiredRole).Select(g => new { role = g.Key, count = g.Count() }).ToListAsync(ct);
        return Ok(new { year = selectedYear, generatedAtUtc = DateTime.UtcNow, currencies, runs,
            pendingApprovals = pendingSteps.Sum(x => x.count), approvalsByRole = pendingSteps });
    }

    [HttpGet("hr"), Authorize(Roles = "SystemAdmin,HR")]
    public async Task<IActionResult> HumanResources([FromQuery] int? year, CancellationToken ct)
    {
        var selectedYear = year ?? DateTime.UtcNow.Year;
        if (selectedYear is < 2000 or > 2200) return BadRequest(new { message = "Invalid year." });
        var scoped = await DepartmentScope.ApplyAsync(db.Employees.AsNoTracking(), User, db, ct);
        var employees = await scoped.Select(x => new { x.Id, x.Department, x.IsActive }).ToListAsync(ct);
        var ids = employees.Select(x => x.Id).ToArray();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var attendance = await db.AttendanceRecords.AsNoTracking().Where(x => ids.Contains(x.EmployeeId) && x.WorkDate >= monthStart && x.WorkDate <= today)
            .GroupBy(x => x.Status).Select(g => new { status = g.Key.ToString(), records = g.Count() }).ToListAsync(ct);
        var pendingLeave = await db.LeaveRequests.AsNoTracking().Where(x => ids.Contains(x.EmployeeId) && x.Status == LeaveRequestStatus.Pending)
            .Select(x => x.RequestedDays).ToListAsync(ct);
        var departmentBreakdown = employees.GroupBy(x => x.Department)
            .Select(g => new { department = g.Key, total = g.Count(), active = g.Count(x => x.IsActive) })
            .OrderByDescending(x => x.total).ToList();
        var contractsExpiring = await db.EmployeeContracts.AsNoTracking()
            .Where(x => ids.Contains(x.EmployeeId) && x.EndDate.HasValue && x.EndDate.Value >= today && x.EndDate.Value <= today.AddDays(60))
            .CountAsync(ct);
        return Ok(new { year = selectedYear, generatedAtUtc = DateTime.UtcNow, headcount = employees.Count,
            activeEmployees = employees.Count(x => x.IsActive), inactiveEmployees = employees.Count(x => !x.IsActive),
            pendingLeaveRequests = pendingLeave.Count, pendingLeaveDays = pendingLeave.Sum(), contractsExpiringIn60Days = contractsExpiring,
            attendanceThisMonth = attendance, departments = departmentBreakdown });
    }
}
