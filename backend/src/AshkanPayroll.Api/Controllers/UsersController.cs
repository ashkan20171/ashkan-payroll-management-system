using AshkanPayroll.Domain;
using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
namespace AshkanPayroll.Api.Controllers;
public sealed record CreateUserRequest(string Email,string DisplayName,string TemporaryPassword,string Role);
[ApiController,Authorize(Roles="SystemAdmin"),Route("api/v1/users")]
public sealed class UsersController(UserManager<AppUser> users,RoleManager<IdentityRole<Guid>> roles,PayrollDbContext db) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> GetAll(CancellationToken ct){var result=new List<object>();foreach(var user in users.Users.OrderBy(x=>x.Email).ToList()){var userRoles=await users.GetRolesAsync(user);result.Add(new{id=user.Id,email=user.Email,displayName=user.DisplayName,isEnabled=user.IsEnabled,roles=userRoles});}return Ok(result);}
    [HttpGet("roles")] public IActionResult GetRoles()=>Ok(roles.Roles.Select(x=>x.Name));
    [HttpPost] public async Task<IActionResult> Create(CreateUserRequest request)
    {
        if(string.IsNullOrWhiteSpace(request.Email)||string.IsNullOrWhiteSpace(request.DisplayName)||string.IsNullOrWhiteSpace(request.TemporaryPassword))return BadRequest(new{message="Email, display name and temporary password are required."});
        if(!await roles.RoleExistsAsync(request.Role))return BadRequest(new{message="Unknown role."});
        var user=new AppUser{UserName=request.Email.Trim(),Email=request.Email.Trim(),DisplayName=request.DisplayName.Trim(),EmailConfirmed=true};var created=await users.CreateAsync(user,request.TemporaryPassword);if(!created.Succeeded)return BadRequest(new{errors=created.Errors.Select(x=>x.Description)});await users.AddToRoleAsync(user,request.Role);await WriteAudit("CreateUser",user.Id.ToString());return Created($"/api/v1/users/{user.Id}",new{id=user.Id,email=user.Email,displayName=user.DisplayName,roles=new[]{request.Role}});
    }
    [HttpPatch("{id:guid}/roles")] public async Task<IActionResult> SetRole(Guid id,[FromBody] string role){var user=await users.FindByIdAsync(id.ToString());if(user is null)return NotFound();if(!await roles.RoleExistsAsync(role))return BadRequest(new{message="Unknown role."});var current=await users.GetRolesAsync(user);var removed=await users.RemoveFromRolesAsync(user,current);if(!removed.Succeeded)return BadRequest(removed.Errors);var added=await users.AddToRoleAsync(user,role);if(!added.Succeeded)return BadRequest(added.Errors);await WriteAudit("ChangeUserRole",id.ToString());return NoContent();}
    [HttpPatch("{id:guid}/status")] public async Task<IActionResult> SetStatus(Guid id,[FromBody] bool enabled){var user=await users.FindByIdAsync(id.ToString());if(user is null)return NotFound();user.IsEnabled=enabled;var result=await users.UpdateAsync(user);if(!result.Succeeded)return BadRequest(result.Errors);await WriteAudit(enabled?"EnableUser":"DisableUser",id.ToString());return NoContent();}
    private async Task WriteAudit(string action,string entityId){db.AuditLogs.Add(new AuditLog{UserId=Guid.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,out var id)?id:null,Actor=User.Identity?.Name??"unknown",Action=action,EntityName="User",EntityId=entityId,IpAddress=HttpContext.Connection.RemoteIpAddress?.ToString()});await db.SaveChangesAsync();}
}
