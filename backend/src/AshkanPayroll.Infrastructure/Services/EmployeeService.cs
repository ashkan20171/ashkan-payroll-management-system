using AshkanPayroll.Application;
using AshkanPayroll.Domain;
using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
namespace AshkanPayroll.Infrastructure.Services;
public sealed class EmployeeService(PayrollDbContext db) : IEmployeeService
{
    public async Task<IReadOnlyList<EmployeeResponse>> GetAllAsync(CancellationToken ct) => await db.Employees.AsNoTracking().OrderBy(x => x.LastName).Select(x => new EmployeeResponse(x.Id,x.EmployeeNumber,x.FirstName,x.LastName,x.Email,x.PhoneNumber,x.Department,x.JobTitle,x.BaseSalary,x.IsActive,x.HireDate)).ToListAsync(ct);
    public async Task<EmployeeResponse?> GetByIdAsync(Guid id, CancellationToken ct) => (await db.Employees.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct))?.ToResponse();
    public async Task<EmployeeResponse> CreateAsync(CreateEmployeeRequest request, CancellationToken ct)
    {
        if (await db.Employees.AnyAsync(x => x.EmployeeNumber == request.EmployeeNumber || x.Email == request.Email, ct)) throw new InvalidOperationException("Employee number or email already exists.");
        var employee = new Employee { EmployeeNumber=request.EmployeeNumber.Trim(), FirstName=request.FirstName.Trim(), LastName=request.LastName.Trim(), Email=request.Email.Trim().ToLowerInvariant(), PhoneNumber=request.PhoneNumber, Department=request.Department.Trim(), JobTitle=request.JobTitle.Trim(), BaseSalary=request.BaseSalary, HireDate=request.HireDate };
        db.Employees.Add(employee); await db.SaveChangesAsync(ct); return employee.ToResponse();
    }
}
