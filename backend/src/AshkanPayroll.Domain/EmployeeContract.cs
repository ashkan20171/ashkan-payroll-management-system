namespace AshkanPayroll.Domain;
public enum ContractType { Permanent, FixedTerm, Probation, PartTime, ProjectBased }
public enum ContractStatus { Draft, Active, Expired, Terminated }
public sealed class EmployeeContract
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public string ContractNumber { get; set; } = "";
    public ContractType Type { get; set; }
    public ContractStatus Status { get; set; } = ContractStatus.Draft;
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public decimal BaseSalary { get; set; }
    public string Currency { get; set; } = "IRR";
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
