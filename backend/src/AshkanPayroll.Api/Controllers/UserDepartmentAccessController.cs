using System.Security.Claims;
using AshkanPayroll.Domain;
using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace AshkanPayroll.Api.Controllers;
[ApiController,Authorize(Roles="SystemAdmin"),Route("api/v1/users/{userId:guid}/departments")]
public sealed class UserDepartmentAccessController(PayrollDbContext db):ControllerBase {
 [HttpGet] public async Task<IActionResult> Get(Guid userId,CancellationToken ct){ if(!await db.Users.AnyAsync(x=>x.Id==userId,ct))return NotFound(); return Ok(await db.UserDepartmentAccesses.Where(x=>x.UserId==userId).Join(db.Departments,a=>a.DepartmentId,d=>d.Id,(a,d)=>new{id=d.Id,d.Code,d.Name}).ToListAsync(ct)); }
 [HttpPut] public async Task<IActionResult> Replace(Guid userId,[FromBody] Guid[] departmentIds,CancellationToken ct){ if(!await db.Users.AnyAsync(x=>x.Id==userId,ct))return NotFound(); if(departmentIds.Distinct().Count()!=departmentIds.Length)return BadRequest(new{message="Duplicate department ids are not allowed."}); var valid=await db.Departments.CountAsync(x=>departmentIds.Contains(x.Id)&&x.IsActive,ct); if(valid!=departmentIds.Length)return BadRequest(new{message="Every assigned department must exist and be active."}); var old=await db.UserDepartmentAccesses.Where(x=>x.UserId==userId).ToListAsync(ct);db.UserDepartmentAccesses.RemoveRange(old);var actor=Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:(Guid?)null;foreach(var dep in departmentIds)db.UserDepartmentAccesses.Add(new UserDepartmentAccess{UserId=userId,DepartmentId=dep,GrantedByUserId=actor});db.AuditLogs.Add(new AuditLog{UserId=actor,Actor=User.Identity?.Name??"unknown",Action="ReplaceDepartmentAccess",EntityName="User",EntityId=userId.ToString(),IpAddress=HttpContext.Connection.RemoteIpAddress?.ToString()});await db.SaveChangesAsync(ct);return NoContent();}
}
