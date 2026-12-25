namespace AshkanPayroll.Domain;

public sealed class EmployeeDocument
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }
    public required string OriginalFileName { get; set; }
    public required string StorageFileName { get; set; }
    public required string ContentType { get; set; }
    public long SizeBytes { get; set; }
    public required string Sha256 { get; set; }
    public required string Category { get; set; }
    public string? Description { get; set; }
    public required string UploadedBy { get; set; }
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
    public Employee? Employee { get; set; }
}
