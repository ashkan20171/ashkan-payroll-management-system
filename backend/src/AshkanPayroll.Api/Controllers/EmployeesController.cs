using AshkanPayroll.Api;
using AshkanPayroll.Application;
using AshkanPayroll.Domain;
using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace AshkanPayroll.Api.Controllers;
public sealed record UpdateEmployeeRequest(string FirstName,string LastName,string Email,string? PhoneNumber,string Department,string JobTitle,decimal BaseSalary,bool IsActive,DateOnly HireDate);
[ApiController, Authorize, Route("api/v1/[controller]")]
public sealed class EmployeesController(IEmployeeService service, PayrollDbContext db) : ControllerBase
{
    [HttpGet,Authorize(Roles="SystemAdmin,HR,Payroll,Viewer")] public async Task<ActionResult<IReadOnlyList<EmployeeResponse>>> GetAll(CancellationToken ct) { var q=await DepartmentScope.ApplyAsync(db.Employees.AsNoTracking(),User,db,ct); return Ok(await q.OrderBy(x=>x.LastName).Select(x=>new EmployeeResponse(x.Id,x.EmployeeNumber,x.FirstName,x.LastName,x.Email,x.PhoneNumber,x.Department,x.JobTitle,x.BaseSalary,x.IsActive,x.HireDate)).ToListAsync(ct)); }
    [HttpGet("{id:guid}"),Authorize(Roles="SystemAdmin,HR,Payroll,Viewer")] public async Task<ActionResult<EmployeeResponse>> GetById(Guid id,CancellationToken ct) { var q=await DepartmentScope.ApplyAsync(db.Employees.AsNoTracking(),User,db,ct); var employee=await q.Where(x=>x.Id==id).Select(x=>new EmployeeResponse(x.Id,x.EmployeeNumber,x.FirstName,x.LastName,x.Email,x.PhoneNumber,x.Department,x.JobTitle,x.BaseSalary,x.IsActive,x.HireDate)).FirstOrDefaultAsync(ct); return employee is null?NotFound():Ok(employee); }
    [HttpPost,Authorize(Roles="SystemAdmin,HR")] public async Task<ActionResult<EmployeeResponse>> Create(CreateEmployeeRequest request,CancellationToken ct)
    {
        if (request.BaseSalary<0 || string.IsNullOrWhiteSpace(request.EmployeeNumber) || string.IsNullOrWhiteSpace(request.Email)) return BadRequest(new { message="Employee number, email and a non-negative salary are required." });
        try { var result=await service.CreateAsync(request,ct); await Audit("Create",result.Id.ToString(),ct); await db.SaveChangesAsync(ct); return CreatedAtAction(nameof(GetById),new { id=result.Id },result); } catch(InvalidOperationException ex){return Conflict(new {message=ex.Message});}
    }
    [HttpPut("{id:guid}"),Authorize(Roles="SystemAdmin,HR")] public async Task<IActionResult> Update(Guid id,UpdateEmployeeRequest request,CancellationToken ct)
    {
        var scoped=await DepartmentScope.ApplyAsync(db.Employees.AsQueryable(),User,db,ct); var item=await scoped.FirstOrDefaultAsync(x=>x.Id==id,ct); if(item is null)return NotFound();
        if(request.BaseSalary<0 || string.IsNullOrWhiteSpace(request.Email))return BadRequest(new {message="Email is required and salary cannot be negative."});
        if(await db.Employees.AnyAsync(x=>x.Id!=id && x.Email==request.Email,ct))return Conflict(new {message="Email already belongs to another employee."});
        item.FirstName=request.FirstName.Trim();item.LastName=request.LastName.Trim();item.Email=request.Email.Trim().ToLowerInvariant();item.PhoneNumber=request.PhoneNumber;item.Department=request.Department.Trim();item.JobTitle=request.JobTitle.Trim();item.BaseSalary=request.BaseSalary;item.IsActive=request.IsActive;item.HireDate=request.HireDate;item.UpdatedAtUtc=DateTime.UtcNow;
        await Audit("Update",id.ToString(),ct); await db.SaveChangesAsync(ct); return NoContent();
    }
    [HttpDelete("{id:guid}"),Authorize(Roles="SystemAdmin,HR")] public async Task<IActionResult> Delete(Guid id,CancellationToken ct)
    {
        var scoped=await DepartmentScope.ApplyAsync(db.Employees.AsQueryable(),User,db,ct); var item=await scoped.FirstOrDefaultAsync(x=>x.Id==id,ct);if(item is null)return NotFound();item.IsActive=false;item.UpdatedAtUtc=DateTime.UtcNow;await Audit("Deactivate",id.ToString(),ct);await db.SaveChangesAsync(ct);return NoContent();
    }
    private async Task Audit(string action,string entityId,CancellationToken ct){var raw=User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;db.AuditLogs.Add(new AuditLog{UserId=Guid.TryParse(raw,out var id)?id:null,Actor=User.Identity?.Name??"unknown",Action=action,EntityName="Employee",EntityId=entityId,IpAddress=HttpContext.Connection.RemoteIpAddress?.ToString()});}
}
