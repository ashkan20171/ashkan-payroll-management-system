using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AshkanPayroll.Domain;
using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
namespace AshkanPayroll.Api.Controllers;
public sealed record LoginRequest(string Email, string Password);
public sealed record AuthUserDto(Guid Id, string Email, string DisplayName, IReadOnlyList<string> Roles);
public sealed record AuthResponse(string AccessToken, DateTime ExpiresAtUtc, AuthUserDto User);
[ApiController, Route("api/v1/auth")]
public sealed class AuthController(UserManager<AppUser> users, SignInManager<AppUser> signIn, IConfiguration configuration, PayrollDbContext db) : ControllerBase
{
    [HttpPost("login"), AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsEnabled) return Unauthorized(new { message = "Invalid email or password." });
        var result = await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded) return Unauthorized(new { message = result.IsLockedOut ? "Account temporarily locked. Try again later." : "Invalid email or password." });
        var roles = await users.GetRolesAsync(user); var expires = DateTime.UtcNow.AddMinutes(configuration.GetValue<int>("Jwt:AccessTokenMinutes", 30));
        var claims = new List<Claim> { new(JwtRegisteredClaimNames.Sub, user.Id.ToString()), new(ClaimTypes.NameIdentifier, user.Id.ToString()), new(ClaimTypes.Name, user.DisplayName), new(JwtRegisteredClaimNames.Email, user.Email ?? "") };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        var section = configuration.GetSection("Jwt"); var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(section["Key"]!));
        var token = new JwtSecurityToken(section["Issuer"], section["Audience"], claims, expires: expires, signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        db.AuditLogs.Add(new AuditLog { UserId=user.Id, Actor=user.Email!, Action="Login", EntityName="Authentication", IpAddress=HttpContext.Connection.RemoteIpAddress?.ToString() }); await db.SaveChangesAsync(ct);
        return Ok(new AuthResponse(new JwtSecurityTokenHandler().WriteToken(token), expires, new AuthUserDto(user.Id, user.Email!, user.DisplayName, roles.ToArray())));
    }
    [HttpGet("me"), Authorize]
    public async Task<ActionResult<AuthUserDto>> Me() { var user = await users.GetUserAsync(User); if (user is null) return Unauthorized(); var roles = await users.GetRolesAsync(user); return Ok(new AuthUserDto(user.Id, user.Email!, user.DisplayName, roles.ToArray())); }
}
