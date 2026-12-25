namespace AshkanPayroll.Domain;

public enum PayComponentKind { Earning, Deduction }
public enum PayComponentBasis { FixedAmount, PercentageOfBaseSalary }
public enum PayrollRunStatus { Draft=0, Calculated=1, PendingApproval=2, Approved=3, Paid=4, Cancelled=5, Closed=6 }
public enum PayrollAdjustmentKind { Earning, Deduction }

public sealed class PayComponent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public PayComponentKind Kind { get; set; }
    public PayComponentBasis Basis { get; set; }
    public decimal Amount { get; set; }
    public bool IsTaxable { get; set; }
    public bool IsActive { get; set; } = true;
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class EmployeePayComponent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid PayComponentId { get; set; }
    public PayComponent? PayComponent { get; set; }
    public decimal? OverrideAmount { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class PayrollRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int Year { get; set; }
    public int Month { get; set; }
    public string Currency { get; set; } = "IRR";
    public PayrollRunStatus Status { get; set; } = PayrollRunStatus.Draft;
    public int EmployeeCount { get; set; }
    public decimal TotalEarnings { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal TotalNetPay { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CalculatedAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
    public Guid? ClosedByUserId { get; set; }
    public ICollection<PayrollLine> Lines { get; set; } = new List<PayrollLine>();
}

public sealed class PayrollLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PayrollRunId { get; set; }
    public PayrollRun? PayrollRun { get; set; }
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public decimal BaseSalary { get; set; }
    public decimal Earnings { get; set; }
    public decimal Deductions { get; set; }
    public decimal GrossPay { get; set; }
    public decimal NetPay { get; set; }
    public decimal TaxableIncome { get; set; }
    public decimal IncomeTax { get; set; }
    public decimal EmployeeInsurance { get; set; }
    public decimal EmployerInsurance { get; set; }
    public string Currency { get; set; } = "IRR";
    public ICollection<PayrollLineItem> Items { get; set; } = new List<PayrollLineItem>();
}

public sealed class PayrollLineItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PayrollLineId { get; set; }
    public PayrollLine? PayrollLine { get; set; }
    public string ComponentCode { get; set; } = "";
    public string ComponentName { get; set; } = "";
    public PayComponentKind Kind { get; set; }
    public decimal Amount { get; set; }
    public bool IsTaxable { get; set; }
}


// Jurisdiction-specific rules are configuration data, not embedded legal assumptions.
public sealed class TaxRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string JurisdictionCode { get; set; } = "";
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal RatePercent { get; set; }
    public decimal? MonthlyTaxableCap { get; set; }
    public decimal MonthlyAllowance { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class InsuranceRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string JurisdictionCode { get; set; } = "";
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal EmployeeRatePercent { get; set; }
    public decimal EmployerRatePercent { get; set; }
    public decimal? MonthlyContributionCap { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
}


public sealed class PayrollAdjustment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public PayrollAdjustmentKind Kind { get; set; }
    public string Code { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Amount { get; set; }
    public bool IsTaxable { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? CreatedByUserId { get; set; }
}

public sealed class LeaveEntitlement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public int Year { get; set; }
    public decimal AnnualDays { get; set; }
    public decimal CarryOverDays { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
