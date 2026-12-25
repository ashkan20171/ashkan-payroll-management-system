using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace AshkanPayroll.Api.Controllers;
[ApiController,Authorize(Roles="SystemAdmin"),Route("api/v1/audit-logs")]
public sealed class AuditLogsController(PayrollDbContext db):ControllerBase
{
    [HttpGet] public async Task<IActionResult> Get([FromQuery]int page=1,[FromQuery]int pageSize=25,CancellationToken ct=default){page=Math.Max(1,page);pageSize=Math.Clamp(pageSize,1,100);var query=db.AuditLogs.AsNoTracking().OrderByDescending(x=>x.OccurredAtUtc);var total=await query.CountAsync(ct);var items=await query.Skip((page-1)*pageSize).Take(pageSize).ToListAsync(ct);return Ok(new{items,total,page,pageSize});}
}
