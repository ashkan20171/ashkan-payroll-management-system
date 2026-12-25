using System.Security.Claims;
using AshkanPayroll.Domain;
using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AshkanPayroll.Api.Controllers;

public sealed record ApprovalActionRequest(string? Comment);

[ApiController, Authorize, Route("api/v1/payroll-workflow")]
public sealed class PayrollWorkflowController(PayrollDbContext db) : ControllerBase
{
    [HttpPost("{runId:guid}/start"), Authorize(Roles = "SystemAdmin,Payroll")]
    public async Task<IActionResult> Start(Guid runId, CancellationToken ct)
    {
        var run = await db.PayrollRuns.SingleOrDefaultAsync(x => x.Id == runId, ct);
        if (run is null) return NotFound();
        if (run.Status != PayrollRunStatus.PendingApproval) return Conflict(new { message = "Only a submitted payroll run can enter the approval workflow." });
        if (await db.PayrollApprovalSteps.AnyAsync(x => x.PayrollRunId == runId, ct)) return Conflict(new { message = "Approval workflow already exists." });
        db.PayrollApprovalSteps.AddRange(
            new PayrollApprovalStep { PayrollRunId = runId, Sequence = 1, RequiredRole = "HR" },
            new PayrollApprovalStep { PayrollRunId = runId, Sequence = 2, RequiredRole = "SystemAdmin" });
        db.AuditLogs.Add(new AuditLog { Actor = User.Identity?.Name ?? "unknown", Action = "WorkflowStarted", EntityName = "PayrollRun", EntityId = runId.ToString(), Details = "Two-stage approval workflow created." });
        await db.SaveChangesAsync(ct);
        return Ok(await GetSteps(runId, ct));
    }

    [HttpGet("{runId:guid}"), Authorize(Roles = "SystemAdmin,HR,Payroll")]
    public async Task<IActionResult> Get(Guid runId, CancellationToken ct)
    {
        if (!await db.PayrollRuns.AnyAsync(x => x.Id == runId, ct)) return NotFound();
        return Ok(await GetSteps(runId, ct));
    }

    [HttpPost("steps/{stepId:guid}/approve"), Authorize(Roles = "SystemAdmin,HR")]
    public Task<IActionResult> Approve(Guid stepId, ApprovalActionRequest request, CancellationToken ct) => Act(stepId, true, request, ct);

    [HttpPost("steps/{stepId:guid}/reject"), Authorize(Roles = "SystemAdmin,HR")]
    public Task<IActionResult> Reject(Guid stepId, ApprovalActionRequest request, CancellationToken ct) => Act(stepId, false, request, ct);

    private async Task<IActionResult> Act(Guid stepId, bool approve, ApprovalActionRequest request, CancellationToken ct)
    {
        var step = await db.PayrollApprovalSteps.Include(x => x.PayrollRun).SingleOrDefaultAsync(x => x.Id == stepId, ct);
        if (step is null) return NotFound();
        if (step.Status != PayrollApprovalStatus.Pending) return Conflict(new { message = "This approval step is no longer pending." });
        var current = await db.PayrollApprovalSteps.Where(x => x.PayrollRunId == step.PayrollRunId && x.Status == PayrollApprovalStatus.Pending).OrderBy(x => x.Sequence).FirstAsync(ct);
        if (current.Id != step.Id) return Conflict(new { message = "Approval steps must be completed in sequence." });
        if (!User.IsInRole(step.RequiredRole) && !User.IsInRole("SystemAdmin")) return Forbid();
        if (request.Comment?.Length > 1000) return BadRequest(new { message = "Comment is too long." });
        var userId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : (Guid?)null;
        step.Status = approve ? PayrollApprovalStatus.Approved : PayrollApprovalStatus.Rejected;
        step.ActionedByUserId = userId; step.ActionedAtUtc = DateTime.UtcNow; step.Comment = request.Comment?.Trim();
        if (!approve)
        {
            step.PayrollRun!.Status = PayrollRunStatus.Cancelled;
        }
        else
        {
            var next = await db.PayrollApprovalSteps.AnyAsync(x => x.PayrollRunId == step.PayrollRunId && x.Sequence > step.Sequence && x.Status == PayrollApprovalStatus.Pending, ct);
            if (!next) { step.PayrollRun!.Status = PayrollRunStatus.Approved; step.PayrollRun.ApprovedByUserId = userId; step.PayrollRun.ApprovedAtUtc = DateTime.UtcNow; }
        }
        db.AuditLogs.Add(new AuditLog { UserId = userId, Actor = User.Identity?.Name ?? "unknown", Action = approve ? "PayrollStepApproved" : "PayrollStepRejected", EntityName = "PayrollApprovalStep", EntityId = step.Id.ToString(), Details = request.Comment });
        await db.SaveChangesAsync(ct);
        return Ok(await GetSteps(step.PayrollRunId, ct));
    }

    private async Task<object> GetSteps(Guid runId, CancellationToken ct) => await db.PayrollApprovalSteps.AsNoTracking().Where(x => x.PayrollRunId == runId).OrderBy(x => x.Sequence)
        .Select(x => new { x.Id, x.Sequence, x.RequiredRole, x.Status, x.ActionedByUserId, x.ActionedAtUtc, x.Comment, x.CreatedAtUtc }).ToListAsync(ct);
}
