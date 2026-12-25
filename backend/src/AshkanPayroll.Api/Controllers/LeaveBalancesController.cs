using AshkanPayroll.Api;
using AshkanPayroll.Domain;
using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AshkanPayroll.Api.Controllers;

public sealed record SetLeaveEntitlementRequest(Guid EmployeeId,int Year,decimal AnnualDays,decimal CarryOverDays);

[ApiController,Authorize,Route("api/v1/leave-balances")]
public sealed class LeaveBalancesController(PayrollDbContext db):ControllerBase
{
    [HttpGet,Authorize(Roles="SystemAdmin,HR,Payroll,Viewer")]
    public async Task<IActionResult> Get([FromQuery]int year,CancellationToken ct)
    {
        if(year<2000||year>2200)return BadRequest();
        var scoped=await DepartmentScope.ApplyAsync(db.Employees.AsNoTracking(),User,db,ct);var ids=scoped.Select(x=>x.Id);
        var entitlements=await db.LeaveEntitlements.AsNoTracking().Include(x=>x.Employee).Where(x=>x.Year==year&&ids.Contains(x.EmployeeId)).ToListAsync(ct);
        var approved=await db.LeaveRequests.AsNoTracking().Where(x=>x.Status==LeaveRequestStatus.Approved&&x.StartDate.Year==year&&x.EndDate.Year==year&&ids.Contains(x.EmployeeId)).ToListAsync(ct);
        return Ok(entitlements.Select(x=>new {x.EmployeeId,EmployeeName=x.Employee!.FirstName+" "+x.Employee.LastName,x.Year,x.AnnualDays,x.CarryOverDays,UsedDays=approved.Where(a=>a.EmployeeId==x.EmployeeId&&a.Type==LeaveType.Annual).Sum(a=>a.RequestedDays),RemainingDays=x.AnnualDays+x.CarryOverDays-approved.Where(a=>a.EmployeeId==x.EmployeeId&&a.Type==LeaveType.Annual).Sum(a=>a.RequestedDays)}));
    }

    [HttpPut,Authorize(Roles="SystemAdmin,HR")]
    public async Task<IActionResult> Set(SetLeaveEntitlementRequest r,CancellationToken ct)
    {
        if(r.EmployeeId==Guid.Empty||r.Year<2000||r.Year>2200||r.AnnualDays<0||r.CarryOverDays<0||r.AnnualDays>366||r.CarryOverDays>366)return BadRequest(new{message="Leave entitlement values are invalid."});
        if(!await DepartmentScope.CanAccessAsync(r.EmployeeId,User,db,ct))return NotFound();
        if(!await db.Employees.AnyAsync(x=>x.Id==r.EmployeeId&&x.IsActive,ct))return BadRequest();
        var item=await db.LeaveEntitlements.FirstOrDefaultAsync(x=>x.EmployeeId==r.EmployeeId&&x.Year==r.Year,ct);
        if(item is null){item=new LeaveEntitlement{EmployeeId=r.EmployeeId,Year=r.Year};db.LeaveEntitlements.Add(item);}
        item.AnnualDays=r.AnnualDays;item.CarryOverDays=r.CarryOverDays;item.UpdatedAtUtc=DateTime.UtcNow;await db.SaveChangesAsync(ct);return Ok(new{item.EmployeeId,item.Year,item.AnnualDays,item.CarryOverDays});
    }
}
