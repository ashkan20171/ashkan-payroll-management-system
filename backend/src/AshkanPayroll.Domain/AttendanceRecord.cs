namespace AshkanPayroll.Domain;
public enum AttendanceStatus { Present, Absent, Remote, Holiday, SickLeave, Vacation }
public sealed class AttendanceRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public DateOnly WorkDate { get; set; }
    public TimeOnly? CheckIn { get; set; }
    public TimeOnly? CheckOut { get; set; }
    public int BreakMinutes { get; set; }
    public AttendanceStatus Status { get; set; } = AttendanceStatus.Present;
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public int WorkedMinutes => CheckIn.HasValue && CheckOut.HasValue
        ? Math.Max(0, (int)(CheckOut.Value - CheckIn.Value).TotalMinutes - BreakMinutes) : 0;
}
