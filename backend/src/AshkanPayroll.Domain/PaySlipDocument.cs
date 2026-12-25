namespace AshkanPayroll.Domain;

public enum PaySlipAcknowledgementStatus { Pending = 0, Acknowledged = 1, Disputed = 2 }

public sealed class PaySlipDocument
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PayrollLineId { get; set; }
    public PayrollLine? PayrollLine { get; set; }
    public string DocumentNumber { get; set; } = "";
    public string ContentHash { get; set; } = "";
    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? IssuedByUserId { get; set; }
    public PaySlipAcknowledgementStatus AcknowledgementStatus { get; set; } = PaySlipAcknowledgementStatus.Pending;
    public DateTime? AcknowledgedAtUtc { get; set; }
    public string? AcknowledgementComment { get; set; }
    public string? AcknowledgedBy { get; set; }
}
