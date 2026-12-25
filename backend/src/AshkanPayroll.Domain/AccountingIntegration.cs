namespace AshkanPayroll.Domain;

public sealed class AccountingAccountMapping
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string SourceCode { get; set; } = "";
    public string SourceName { get; set; } = "";
    public string TargetAccountCode { get; set; } = "";
    public string TargetAccountName { get; set; } = "";
    public string EntrySide { get; set; } = "Debit";
    public bool IsActive { get; set; } = true;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public enum AccountingBatchStatus { Prepared = 0, Exported = 1, Accepted = 2, Rejected = 3 }

public sealed class AccountingIntegrationBatch
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PayrollRunId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public string Currency { get; set; } = "";
    public string IdempotencyKey { get; set; } = "";
    public AccountingBatchStatus Status { get; set; } = AccountingBatchStatus.Prepared;
    public string PayloadJson { get; set; } = "";
    public string? ExternalReference { get; set; }
    public string? ResponseSummary { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public Guid? CreatedByUserId { get; set; }
}
