using AshkanPayroll.Domain;
namespace AshkanPayroll.Application;
public sealed record CreateEmployeeRequest(string EmployeeNumber, string FirstName, string LastName, string Email, string? PhoneNumber, string Department, string JobTitle, decimal BaseSalary, DateOnly HireDate);
public sealed record EmployeeResponse(Guid Id, string EmployeeNumber, string FirstName, string LastName, string Email, string? PhoneNumber, string Department, string JobTitle, decimal BaseSalary, bool IsActive, DateOnly HireDate);
public interface IEmployeeService
{
    Task<IReadOnlyList<EmployeeResponse>> GetAllAsync(CancellationToken cancellationToken);
    Task<EmployeeResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<EmployeeResponse> CreateAsync(CreateEmployeeRequest request, CancellationToken cancellationToken);
}
public static class EmployeeMapping
{
    public static EmployeeResponse ToResponse(this Employee e) => new(e.Id,e.EmployeeNumber,e.FirstName,e.LastName,e.Email,e.PhoneNumber,e.Department,e.JobTitle,e.BaseSalary,e.IsActive,e.HireDate);
}
