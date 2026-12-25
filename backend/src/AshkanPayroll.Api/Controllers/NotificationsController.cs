using System.Security.Claims;
using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using AshkanPayroll.Api.Hubs;

namespace AshkanPayroll.Api.Controllers;

[ApiController]
[Route("api/v1/notifications")]
[Authorize]
public sealed class NotificationsController(PayrollDbContext db, IHubContext<NotificationHub> hub) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] bool unreadOnly = false, CancellationToken ct = default)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Unauthorized();
        var query = db.EmployeeNotifications.AsNoTracking().Where(x => x.UserId == userId);
        if (unreadOnly) query = query.Where(x => x.ReadAtUtc == null);
        var rows = await query.OrderByDescending(x => x.CreatedAtUtc).Take(100)
            .Select(x => new { x.Id, x.Type, x.Title, x.Message, x.ReferenceType, x.ReferenceId, x.CreatedAtUtc, x.ReadAtUtc }).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Unauthorized();
        var row = await db.EmployeeNotifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);
        if (row is null) return NotFound();
        row.ReadAtUtc ??= DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await hub.Clients.Group($"user:{userId}").SendAsync("notification.updated", new { id = row.Id, readAtUtc = row.ReadAtUtc }, ct);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Unauthorized();
        var rows = await db.EmployeeNotifications.Where(x => x.UserId == userId && x.ReadAtUtc == null).ToListAsync(ct);
        foreach (var row in rows) row.ReadAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await hub.Clients.Group($"user:{userId}").SendAsync("notifications.readAll", new { updated = rows.Count }, ct);
        return Ok(new { updated = rows.Count });
    }
}
