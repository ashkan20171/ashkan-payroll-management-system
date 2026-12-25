using AshkanPayroll.Domain;
using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace AshkanPayroll.Api.Controllers;
public sealed record DepartmentRequest(string Code, string Name, string? Description);
[ApiController, Authorize, Route("api/v1/departments")]
public sealed class DepartmentsController(PayrollDbContext db) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> GetAll(CancellationToken ct) => Ok(await db.Departments.AsNoTracking().OrderBy(x=>x.Name).ToListAsync(ct));
    [HttpPost, Authorize(Roles="SystemAdmin,HR")] public async Task<IActionResult> Create(DepartmentRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { message="Department code and name are required." });
        var code=request.Code.Trim().ToUpperInvariant(); if (await db.Departments.AnyAsync(x=>x.Code==code,ct)) return Conflict(new { message="Department code already exists." });
        var item=new Department { Code=code, Name=request.Name.Trim(), Description=request.Description?.Trim() }; db.Departments.Add(item);
        db.AuditLogs.Add(new AuditLog { UserId=Guid.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,out var id)?id:null, Actor=User.Identity?.Name??"unknown", Action="Create", EntityName="Department", EntityId=item.Id.ToString() }); await db.SaveChangesAsync(ct); return CreatedAtAction(nameof(GetAll),new { id=item.Id },item);
    }
    [HttpPut("{id:guid}"), Authorize(Roles="SystemAdmin,HR")] public async Task<IActionResult> Update(Guid id, DepartmentRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { message="Department code and name are required." });
        var item=await db.Departments.FirstOrDefaultAsync(x=>x.Id==id,ct); if(item is null)return NotFound();
        var code=request.Code.Trim().ToUpperInvariant();
        if(await db.Departments.AnyAsync(x=>x.Id!=id && x.Code==code,ct))return Conflict(new {message="Department code already exists."});
        item.Code=code; item.Name=request.Name.Trim(); item.Description=request.Description?.Trim();
        db.AuditLogs.Add(new AuditLog { UserId=Guid.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,out var actorId)?actorId:null, Actor=User.Identity?.Name??"unknown", Action="Update", EntityName="Department", EntityId=id.ToString(), IpAddress=HttpContext.Connection.RemoteIpAddress?.ToString() });
        await db.SaveChangesAsync(ct); return NoContent();
    }
    [HttpDelete("{id:guid}"), Authorize(Roles="SystemAdmin,HR")] public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        var item=await db.Departments.FirstOrDefaultAsync(x=>x.Id==id,ct); if(item is null)return NotFound();
        item.IsActive=false;
        db.AuditLogs.Add(new AuditLog { UserId=Guid.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,out var actorId)?actorId:null, Actor=User.Identity?.Name??"unknown", Action="Deactivate", EntityName="Department", EntityId=id.ToString(), IpAddress=HttpContext.Connection.RemoteIpAddress?.ToString() });
        await db.SaveChangesAsync(ct); return NoContent();
    }

}
