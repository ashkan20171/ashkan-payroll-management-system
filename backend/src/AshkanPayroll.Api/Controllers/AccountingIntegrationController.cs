using System.Security.Claims;
using System.Text.Json;
using AshkanPayroll.Api;
using AshkanPayroll.Domain;
using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AshkanPayroll.Api.Controllers;

[ApiController, Authorize(Roles = "SystemAdmin,Payroll"), Route("api/v1/accounting-integration")]
public sealed class AccountingIntegrationController(PayrollDbContext db) : ControllerBase
{
    private static readonly string[] RequiredCodes = ["SALARY_EXPENSE", "EMPLOYER_INSURANCE_EXPENSE", "NET_PAYABLE", "INCOME_TAX_PAYABLE", "EMPLOYEE_INSURANCE_PAYABLE", "OTHER_DEDUCTIONS_PAYABLE", "EMPLOYER_INSURANCE_PAYABLE"];

    [HttpGet("mappings")]
    public async Task<IActionResult> GetMappings(CancellationToken ct) => Ok(await db.AccountingAccountMappings.AsNoTracking().OrderBy(x => x.SourceCode).ToListAsync(ct));

    [HttpPut("mappings")]
    [Authorize(Roles = "SystemAdmin")]
    public async Task<IActionResult> SaveMappings([FromBody] List<MappingInput> inputs, CancellationToken ct)
    {
        if (inputs.Count > 100) return BadRequest(new { message = "At most 100 mappings are allowed per request." });
        if (inputs.Any(x => string.IsNullOrWhiteSpace(x.SourceCode) || string.IsNullOrWhiteSpace(x.TargetAccountCode) || string.IsNullOrWhiteSpace(x.TargetAccountName) || x.SourceCode.Length > 64 || x.TargetAccountCode.Length > 64 || x.TargetAccountName.Length > 160 || (x.EntrySide != "Debit" && x.EntrySide != "Credit")))
            return BadRequest(new { message = "Mapping fields are invalid." });
        if (inputs.Select(x => x.SourceCode.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != inputs.Count)
            return BadRequest(new { message = "Duplicate source codes are not allowed." });
        var existing = await db.AccountingAccountMappings.ToListAsync(ct);
        foreach (var input in inputs)
        {
            var code = input.SourceCode.Trim().ToUpperInvariant();
            var row = existing.FirstOrDefault(x => x.SourceCode == code);
            if (row is null) { row = new AccountingAccountMapping { SourceCode = code, SourceName = input.SourceName.Trim() }; db.AccountingAccountMappings.Add(row); }
            row.SourceName = input.SourceName.Trim(); row.TargetAccountCode = input.TargetAccountCode.Trim(); row.TargetAccountName = input.TargetAccountName.Trim(); row.EntrySide = input.EntrySide; row.IsActive = input.IsActive; row.UpdatedAtUtc = DateTime.UtcNow;
        }
        await db.SaveChangesAsync(ct);
        await AuditAsync("AccountingMappingsUpdated", "AccountingAccountMapping", null, $"Mappings submitted: {inputs.Count}", ct);
        return Ok(await db.AccountingAccountMappings.AsNoTracking().OrderBy(x => x.SourceCode).ToListAsync(ct));
    }

    [HttpPost("batches/prepare")]
    public async Task<IActionResult> PrepareBatch([FromBody] PrepareBatchInput input, CancellationToken ct)
    {
        if (input.Year is < 2000 or > 2200 || input.Month is < 1 or > 12) return BadRequest(new { message = "Invalid payroll period." });
        var run = await db.PayrollRuns.Include(x => x.Lines).ThenInclude(x => x.Employee)
            .FirstOrDefaultAsync(x => x.Year == input.Year && x.Month == input.Month, ct);
        if (run is null) return NotFound(new { message = "Payroll run was not found." });
        if (run.Status is not (PayrollRunStatus.Approved or PayrollRunStatus.Paid or PayrollRunStatus.Closed))
            return Conflict(new { message = "Only approved, paid or closed payroll runs can be prepared." });
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";
        var idempotencyKey = $"PAYROLL:{run.Id:N}:ACCOUNTING:{actorId}:V1";
        var existingBatch = await db.AccountingIntegrationBatches.AsNoTracking().FirstOrDefaultAsync(x => x.IdempotencyKey == idempotencyKey, ct);
        if (existingBatch is not null) return Ok(existingBatch);

        var scoped = await DepartmentScope.ApplyAsync(db.Employees.AsNoTracking(), User, db, ct);
        var allowed = (await scoped.Select(x => x.Id).ToListAsync(ct)).ToHashSet();
        var lines = run.Lines.Where(x => allowed.Contains(x.EmployeeId)).ToList();
        if (lines.Count == 0) return NotFound(new { message = "No payroll lines are available in your department scope." });
        var mappings = await db.AccountingAccountMappings.AsNoTracking().Where(x => x.IsActive).ToDictionaryAsync(x => x.SourceCode, ct);
        var missing = RequiredCodes.Where(x => !mappings.ContainsKey(x)).ToArray();
        if (missing.Length > 0) return Conflict(new { message = "Required account mappings are missing.", missingSourceCodes = missing });

        var entries = new List<JournalEntry>();
        foreach (var line in lines)
        {
            var other = Math.Max(0m, line.Deductions - line.IncomeTax - line.EmployeeInsurance);
            Add("SALARY_EXPENSE", line.GrossPay);
            Add("EMPLOYER_INSURANCE_EXPENSE", line.EmployerInsurance);
            Add("NET_PAYABLE", line.NetPay);
            Add("INCOME_TAX_PAYABLE", line.IncomeTax);
            Add("EMPLOYEE_INSURANCE_PAYABLE", line.EmployeeInsurance);
            Add("OTHER_DEDUCTIONS_PAYABLE", other);
            Add("EMPLOYER_INSURANCE_PAYABLE", line.EmployerInsurance);
            void Add(string source, decimal amount)
            {
                if (amount == 0m) return;
                var map = mappings[source];
                var debit = map.EntrySide == "Debit" ? amount : 0m;
                var credit = map.EntrySide == "Credit" ? amount : 0m;
                entries.Add(new JournalEntry(source, map.TargetAccountCode, map.TargetAccountName, map.EntrySide, debit, credit, line.Currency, line.Employee?.EmployeeNumber ?? "", line.Employee?.Department ?? ""));
            }
        }
        var totalDebit = entries.Sum(x => x.Debit); var totalCredit = entries.Sum(x => x.Credit);
        if (Math.Abs(totalDebit - totalCredit) > 0.01m) return Conflict(new { message = "Journal is not balanced; batch was not created.", totalDebit, totalCredit });
        var batch = new AccountingIntegrationBatch { PayrollRunId = run.Id, Year = run.Year, Month = run.Month, Currency = run.Currency,
            IdempotencyKey = idempotencyKey, PayloadJson = JsonSerializer.Serialize(new { schemaVersion = "1.0", source = "AshkanPayroll", period = $"{run.Year}-{run.Month:00}", currency = run.Currency, totalDebit, totalCredit, entries }),
            CreatedByUserId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null };
        db.AccountingIntegrationBatches.Add(batch);
        await db.SaveChangesAsync(ct);
        await AuditAsync("AccountingBatchPrepared", "AccountingIntegrationBatch", batch.Id.ToString(), $"Period {run.Year}-{run.Month:00}; rows {entries.Count}; balanced {totalDebit}", ct);
        return CreatedAtAction(nameof(GetBatch), new { id = batch.Id }, new { batch.Id, batch.Year, batch.Month, batch.Currency, batch.Status, batch.CreatedAtUtc, totalDebit, totalCredit, entryCount = entries.Count, batch.IdempotencyKey });
    }

    [HttpGet("batches")]
    public async Task<IActionResult> GetBatches(CancellationToken ct)
    {
        var query = db.AccountingIntegrationBatches.AsNoTracking();
        if (!User.IsInRole("SystemAdmin")) { if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId)) return Forbid(); query = query.Where(x => x.CreatedByUserId == actorId); }
        return Ok(await query.OrderByDescending(x => x.CreatedAtUtc).Select(x => new { x.Id, x.Year, x.Month, x.Currency, x.Status, x.ExternalReference, x.ResponseSummary, x.CreatedAtUtc, x.UpdatedAtUtc, x.IdempotencyKey }).Take(100).ToListAsync(ct));
    }

    [HttpGet("batches/{id:guid}")]
    public async Task<IActionResult> GetBatch(Guid id, CancellationToken ct)
    {
        var batch = await db.AccountingIntegrationBatches.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (batch is null) return NotFound();
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!User.IsInRole("SystemAdmin") && batch.CreatedByUserId?.ToString() != actorId) return Forbid();
        return Ok(new { batch.Id, batch.Year, batch.Month, batch.Currency, batch.Status, batch.ExternalReference, batch.ResponseSummary, batch.CreatedAtUtc, batch.UpdatedAtUtc, payload = JsonDocument.Parse(batch.PayloadJson).RootElement.Clone() });
    }

    [HttpPost("batches/{id:guid}/result"), Authorize(Roles = "SystemAdmin")]
    public async Task<IActionResult> RecordExternalResult(Guid id, [FromBody] ExternalResultInput input, CancellationToken ct)
    {
        if (input.Status is not (AccountingBatchStatus.Accepted or AccountingBatchStatus.Rejected)) return BadRequest(new { message = "Only Accepted or Rejected results can be recorded." });
        var batch = await db.AccountingIntegrationBatches.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (batch is null) return NotFound();
        if (batch.Status is AccountingBatchStatus.Accepted or AccountingBatchStatus.Rejected) return Conflict(new { message = "A final result has already been recorded." });
        if (input.ExternalReference?.Length > 128 || input.Summary?.Length > 1000) return BadRequest(new { message = "Result fields exceed their maximum length." });
        batch.Status = input.Status; batch.ExternalReference = input.ExternalReference?.Trim(); batch.ResponseSummary = input.Summary?.Trim(); batch.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await AuditAsync("AccountingExternalResultRecorded", "AccountingIntegrationBatch", id.ToString(), input.Status.ToString(), ct);
        return Ok(new { batch.Id, batch.Status, batch.ExternalReference, batch.ResponseSummary, batch.UpdatedAtUtc });
    }

    private async Task AuditAsync(string action, string entity, string? id, string details, CancellationToken ct)
    {
        db.AuditLogs.Add(new AuditLog { Actor = User.Identity?.Name ?? "unknown", UserId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null, Action = action, EntityName = entity, EntityId = id, Details = details, IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() });
        await db.SaveChangesAsync(ct);
    }

    public sealed record MappingInput(string SourceCode, string SourceName, string TargetAccountCode, string TargetAccountName, string EntrySide, bool IsActive = true);
    public sealed record PrepareBatchInput(int Year, int Month);
    public sealed record ExternalResultInput(AccountingBatchStatus Status, string? ExternalReference, string? Summary);
    private sealed record JournalEntry(string SourceCode, string AccountCode, string AccountName, string Side, decimal Debit, decimal Credit, string Currency, string EmployeeNumber, string Department);
}
