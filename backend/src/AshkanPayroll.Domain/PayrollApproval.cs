namespace AshkanPayroll.Domain;

public enum PayrollApprovalStatus { Pending=0, Approved=1, Rejected=2, Skipped=3 }
public sealed class PayrollApprovalStep
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PayrollRunId { get; set; }
    public PayrollRun? PayrollRun { get; set; }
    public int Sequence { get; set; }
    public string RequiredRole { get; set; } = "HR";
    public PayrollApprovalStatus Status { get; set; } = PayrollApprovalStatus.Pending;
    public Guid? ActionedByUserId { get; set; }
    public DateTime? ActionedAtUtc { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
