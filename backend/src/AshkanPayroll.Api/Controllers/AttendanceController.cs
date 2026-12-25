using AshkanPayroll.Api;
using AshkanPayroll.Domain;
using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AshkanPayroll.Api.Controllers;

public sealed record SaveAttendanceRequest(Guid EmployeeId, DateOnly WorkDate, TimeOnly? CheckIn,
    TimeOnly? CheckOut, int BreakMinutes, AttendanceStatus Status, string? Notes);

[ApiController, Authorize, Route("api/v1/attendance")]
public sealed class AttendanceController(PayrollDbContext db) : ControllerBase
{
    [HttpGet, Authorize(Roles="SystemAdmin,HR,Payroll,Viewer")]
    public async Task<IActionResult> Get([FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        [FromQuery] Guid? employeeId, CancellationToken ct)
    {
        if (from.HasValue && to.HasValue && to < from) return BadRequest(new { message="The end date must not precede the start date." });
        var employees=await DepartmentScope.ApplyAsync(db.Employees.AsNoTracking(),User,db,ct); var allowedIds=employees.Select(x=>x.Id); var query = db.AttendanceRecords.AsNoTracking().Include(x=>x.Employee).Where(x=>allowedIds.Contains(x.EmployeeId)).AsQueryable();
        if (from.HasValue) query=query.Where(x=>x.WorkDate>=from.Value);
        if (to.HasValue) query=query.Where(x=>x.WorkDate<=to.Value);
        if (employeeId.HasValue) query=query.Where(x=>x.EmployeeId==employeeId.Value);
        return Ok(await query.OrderByDescending(x=>x.WorkDate).Select(x=>new {
            x.Id,x.EmployeeId,EmployeeName=x.Employee!.FirstName+" "+x.Employee.LastName,
            x.WorkDate,x.CheckIn,x.CheckOut,x.BreakMinutes,x.Status,x.Notes,x.WorkedMinutes
        }).ToListAsync(ct));
    }

    [HttpPost, Authorize(Roles="SystemAdmin,HR")]
    public async Task<IActionResult> Create(SaveAttendanceRequest request, CancellationToken ct)
    {
        if (request.BreakMinutes < 0 || (request.CheckIn.HasValue && request.CheckOut.HasValue && request.CheckOut <= request.CheckIn))
            return BadRequest(new { message="Attendance times or break duration are invalid." });
        if (!await db.Employees.AnyAsync(x=>x.Id==request.EmployeeId && x.IsActive,ct) || !await DepartmentScope.CanAccessAsync(request.EmployeeId,User,db,ct))
            return BadRequest(new { message="An active employee is required." });
        if (await db.AttendanceRecords.AnyAsync(x=>x.EmployeeId==request.EmployeeId && x.WorkDate==request.WorkDate,ct))
            return Conflict(new { message="Attendance for this employee and date already exists." });
        var item=new AttendanceRecord { EmployeeId=request.EmployeeId,WorkDate=request.WorkDate,CheckIn=request.CheckIn,
            CheckOut=request.CheckOut,BreakMinutes=request.BreakMinutes,Status=request.Status,Notes=request.Notes?.Trim() };
        db.AttendanceRecords.Add(item); await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get),new { employeeId=item.EmployeeId,from=item.WorkDate,to=item.WorkDate },new { item.Id });
    }

    [HttpPut("{id:guid}"), Authorize(Roles="SystemAdmin,HR")]
    public async Task<IActionResult> Update(Guid id, SaveAttendanceRequest request, CancellationToken ct)
    {
        var item=await db.AttendanceRecords.FindAsync([id],ct); if(item is null || !await DepartmentScope.CanAccessAsync(item.EmployeeId,User,db,ct))return NotFound();
        if(item.EmployeeId!=request.EmployeeId || item.WorkDate!=request.WorkDate)return BadRequest(new {message="Employee and work date are immutable; create a corrected record instead."});
        if(request.BreakMinutes<0 || (request.CheckIn.HasValue && request.CheckOut.HasValue && request.CheckOut<=request.CheckIn))
            return BadRequest(new {message="Attendance times or break duration are invalid."});
        item.CheckIn=request.CheckIn;item.CheckOut=request.CheckOut;item.BreakMinutes=request.BreakMinutes;
        item.Status=request.Status;item.Notes=request.Notes?.Trim();await db.SaveChangesAsync(ct);return NoContent();
    }
}
