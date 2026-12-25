namespace AshkanPayroll.Domain;
public sealed class UserDepartmentAccess { public Guid Id { get; set; } = Guid.NewGuid(); public Guid UserId { get; set; } public Guid DepartmentId { get; set; } public DateTime GrantedAtUtc { get; set; } = DateTime.UtcNow; public Guid? GrantedByUserId { get; set; } }
