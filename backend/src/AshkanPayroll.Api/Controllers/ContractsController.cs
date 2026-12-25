using AshkanPayroll.Api;
using AshkanPayroll.Domain;
using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AshkanPayroll.Api.Controllers;

public sealed record CreateContractRequest(Guid EmployeeId, string ContractNumber, ContractType Type,
    DateOnly StartDate, DateOnly? EndDate, decimal BaseSalary, string Currency, string? Notes);
public sealed record UpdateContractStatusRequest(ContractStatus Status);

[ApiController, Authorize, Route("api/v1/contracts")]
public sealed class ContractsController(PayrollDbContext db) : ControllerBase
{
    [HttpGet, Authorize(Roles="SystemAdmin,HR,Payroll,Viewer")]
    public async Task<IActionResult> GetAll([FromQuery] Guid? employeeId, CancellationToken ct)
    {
        var employees=await DepartmentScope.ApplyAsync(db.Employees.AsNoTracking(),User,db,ct); var allowedIds=employees.Select(x=>x.Id); var query = db.EmployeeContracts.AsNoTracking().Include(x => x.Employee).Where(x=>allowedIds.Contains(x.EmployeeId)).AsQueryable();
        if (employeeId.HasValue) query = query.Where(x => x.EmployeeId == employeeId.Value);
        return Ok(await query.OrderByDescending(x => x.StartDate).Select(x => new {
            x.Id, x.EmployeeId, EmployeeName = x.Employee!.FirstName + " " + x.Employee.LastName,
            x.ContractNumber, x.Type, x.Status, x.StartDate, x.EndDate, x.BaseSalary, x.Currency, x.Notes
        }).ToListAsync(ct));
    }

    [HttpPost, Authorize(Roles="SystemAdmin,HR")]
    public async Task<IActionResult> Create(CreateContractRequest request, CancellationToken ct)
    {
        if (request.EmployeeId == Guid.Empty || string.IsNullOrWhiteSpace(request.ContractNumber) ||
            request.BaseSalary < 0 || (request.EndDate.HasValue && request.EndDate < request.StartDate) ||
            string.IsNullOrWhiteSpace(request.Currency) || request.Currency.Trim().Length != 3) return BadRequest(new { message = "Contract details are invalid." });
        if (!await db.Employees.AnyAsync(x => x.Id == request.EmployeeId && x.IsActive, ct) || !await DepartmentScope.CanAccessAsync(request.EmployeeId,User,db,ct))
            return BadRequest(new { message = "An active employee is required." });
        if (await db.EmployeeContracts.AnyAsync(x => x.ContractNumber == request.ContractNumber.Trim(), ct))
            return Conflict(new { message = "Contract number already exists." });
        var item = new EmployeeContract { EmployeeId=request.EmployeeId, ContractNumber=request.ContractNumber.Trim(),
            Type=request.Type, StartDate=request.StartDate, EndDate=request.EndDate, BaseSalary=request.BaseSalary,
            Currency=request.Currency.ToUpperInvariant(), Notes=request.Notes?.Trim(), Status=ContractStatus.Draft };
        db.EmployeeContracts.Add(item);
        db.AuditLogs.Add(new AuditLog { UserId=Guid.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,out var actorId)?actorId:null, Actor=User.Identity?.Name??"unknown", Action="Create", EntityName="EmployeeContract", EntityId=item.Id.ToString(), IpAddress=HttpContext.Connection.RemoteIpAddress?.ToString() });
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetAll), new { employeeId=item.EmployeeId }, new { item.Id, item.ContractNumber, item.Status });
    }


    [HttpPut("{id:guid}"), Authorize(Roles="SystemAdmin,HR")]
    public async Task<IActionResult> Update(Guid id, CreateContractRequest request, CancellationToken ct)
    {
        var item=await db.EmployeeContracts.FirstOrDefaultAsync(x=>x.Id==id,ct); if(item is null || !await DepartmentScope.CanAccessAsync(item.EmployeeId,User,db,ct)) return NotFound();
        if(request.EmployeeId!=item.EmployeeId || string.IsNullOrWhiteSpace(request.ContractNumber) || request.BaseSalary<0 || (request.EndDate.HasValue&&request.EndDate<request.StartDate) || request.Currency.Trim().Length!=3) return BadRequest(new{message="Contract details are invalid; employee cannot be changed."});
        if(await db.EmployeeContracts.AnyAsync(x=>x.Id!=id&&x.ContractNumber==request.ContractNumber.Trim(),ct))return Conflict(new{message="Contract number already exists."});
        item.ContractNumber=request.ContractNumber.Trim();item.Type=request.Type;item.StartDate=request.StartDate;item.EndDate=request.EndDate;item.BaseSalary=request.BaseSalary;item.Currency=request.Currency.Trim().ToUpperInvariant();item.Notes=request.Notes?.Trim();
        db.AuditLogs.Add(new AuditLog{UserId=Guid.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,out var actorId)?actorId:null,Actor=User.Identity?.Name??"unknown",Action="Update",EntityName="EmployeeContract",EntityId=id.ToString(),IpAddress=HttpContext.Connection.RemoteIpAddress?.ToString()});await db.SaveChangesAsync(ct);return NoContent();
    }

    [HttpPatch("{id:guid}/status"), Authorize(Roles="SystemAdmin,HR")]
    public async Task<IActionResult> ChangeStatus(Guid id, UpdateContractStatusRequest request, CancellationToken ct)
    {
        var item = await db.EmployeeContracts.Include(x=>x.Employee).FirstOrDefaultAsync(x=>x.Id==id,ct);
        if (item is null || !await DepartmentScope.CanAccessAsync(item.EmployeeId,User,db,ct)) return NotFound();
        if (request.Status == ContractStatus.Active && item.EndDate.HasValue && item.EndDate < DateOnly.FromDateTime(DateTime.UtcNow))
            return BadRequest(new { message = "An expired contract cannot be activated." });
        item.Status = request.Status;
        db.AuditLogs.Add(new AuditLog { UserId=Guid.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,out var actorId)?actorId:null, Actor=User.Identity?.Name??"unknown", Action="ChangeStatus:"+request.Status, EntityName="EmployeeContract", EntityId=id.ToString(), IpAddress=HttpContext.Connection.RemoteIpAddress?.ToString() });
        await db.SaveChangesAsync(ct); return NoContent();
    }
}
