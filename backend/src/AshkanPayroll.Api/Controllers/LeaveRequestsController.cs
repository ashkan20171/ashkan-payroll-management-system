using AshkanPayroll.Api;
using AshkanPayroll.Domain;
using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AshkanPayroll.Api.Controllers;

public sealed record CreateLeaveRequest(Guid EmployeeId, LeaveType Type, DateOnly StartDate,
    DateOnly EndDate, decimal RequestedDays, string Reason);
public sealed record ReviewLeaveRequest(LeaveRequestStatus Status, string? Comment);

[ApiController, Authorize, Route("api/v1/leave-requests")]
public sealed class LeaveRequestsController(PayrollDbContext db) : ControllerBase
{
    [HttpGet, Authorize(Roles="SystemAdmin,HR,Payroll,Viewer")]
    public async Task<IActionResult> Get([FromQuery] Guid? employeeId, [FromQuery] LeaveRequestStatus? status, CancellationToken ct)
    {
        var employees=await DepartmentScope.ApplyAsync(db.Employees.AsNoTracking(),User,db,ct); var allowedIds=employees.Select(x=>x.Id); var q=db.LeaveRequests.AsNoTracking().Include(x=>x.Employee).Where(x=>allowedIds.Contains(x.EmployeeId)).AsQueryable();
        if(employeeId.HasValue)q=q.Where(x=>x.EmployeeId==employeeId.Value);
        if(status.HasValue)q=q.Where(x=>x.Status==status.Value);
        return Ok(await q.OrderByDescending(x=>x.CreatedAtUtc).Select(x=>new {
            x.Id,x.EmployeeId,EmployeeName=x.Employee!.FirstName+" "+x.Employee.LastName,
            x.Type,x.StartDate,x.EndDate,x.RequestedDays,x.Reason,x.Status,x.ReviewComment,x.CreatedAtUtc
        }).ToListAsync(ct));
    }

    [HttpPost, Authorize(Roles="SystemAdmin,HR")]
    public async Task<IActionResult> Create(CreateLeaveRequest request, CancellationToken ct)
    {
        if(request.EmployeeId==Guid.Empty || request.EndDate<request.StartDate || request.RequestedDays<=0 ||
            string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Length>2000)
            return BadRequest(new {message="Leave request details are invalid."});
        if(!await db.Employees.AnyAsync(x=>x.Id==request.EmployeeId && x.IsActive,ct) || !await DepartmentScope.CanAccessAsync(request.EmployeeId,User,db,ct))
            return BadRequest(new {message="An active employee is required."});
        var overlap=await db.LeaveRequests.AnyAsync(x=>x.EmployeeId==request.EmployeeId &&
            x.Status==LeaveRequestStatus.Approved && x.StartDate<=request.EndDate && x.EndDate>=request.StartDate,ct);
        if(overlap)return Conflict(new {message="Approved leave already overlaps this date range."});
        var item=new LeaveRequest {EmployeeId=request.EmployeeId,Type=request.Type,StartDate=request.StartDate,
            EndDate=request.EndDate,RequestedDays=request.RequestedDays,Reason=request.Reason.Trim()};
        db.LeaveRequests.Add(item);await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get),new {employeeId=item.EmployeeId},new {item.Id,item.Status});
    }

    [HttpPatch("{id:guid}/review"), Authorize(Roles="SystemAdmin,HR")]
    public async Task<IActionResult> Review(Guid id, ReviewLeaveRequest request, CancellationToken ct)
    {
        if(request.Status is not (LeaveRequestStatus.Approved or LeaveRequestStatus.Rejected))
            return BadRequest(new {message="Review status must be Approved or Rejected."});
        var item=await db.LeaveRequests.FirstOrDefaultAsync(x=>x.Id==id,ct);if(item is null || !await DepartmentScope.CanAccessAsync(item.EmployeeId,User,db,ct))return NotFound();
        if(item.Status!=LeaveRequestStatus.Pending)return Conflict(new {message="Only pending requests can be reviewed."});
        if(request.Status==LeaveRequestStatus.Approved)
        {
            var overlap=await db.LeaveRequests.AnyAsync(x=>x.Id!=id && x.EmployeeId==item.EmployeeId &&
                x.Status==LeaveRequestStatus.Approved && x.StartDate<=item.EndDate && x.EndDate>=item.StartDate,ct);
            if(overlap)return Conflict(new {message="Another approved leave overlaps this request."});
        }
        item.Status=request.Status;item.ReviewComment=request.Comment?.Trim();
        var userId=User.FindFirstValue(ClaimTypes.NameIdentifier);
        item.ReviewedByUserId=Guid.TryParse(userId,out var parsed)?parsed:null;item.ReviewedAtUtc=DateTime.UtcNow;
        await db.SaveChangesAsync(ct);return NoContent();
    }
}
