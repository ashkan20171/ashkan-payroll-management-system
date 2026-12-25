using System.Security.Claims;
using AshkanPayroll.Infrastructure.Persistence;
using AshkanPayroll.Domain;
using Microsoft.EntityFrameworkCore;
namespace AshkanPayroll.Api;
public static class DepartmentScope {
 public static async Task<IQueryable<Employee>> ApplyAsync(IQueryable<Employee> query, ClaimsPrincipal user, PayrollDbContext db, CancellationToken ct) {
  if(user.IsInRole("SystemAdmin")) return query;
  var raw=user.FindFirstValue(ClaimTypes.NameIdentifier); if(!Guid.TryParse(raw,out var userId)) return query.Where(_=>false);
  var ids=await db.UserDepartmentAccesses.Where(x=>x.UserId==userId).Select(x=>x.DepartmentId).ToListAsync(ct);
  if(ids.Count==0) return query.Where(_=>false);
  var departments=await db.Departments.Where(x=>ids.Contains(x.Id)&&x.IsActive).Select(x=>new{x.Name,x.Code}).ToListAsync(ct); var names=departments.SelectMany(x=>new[]{x.Name,x.Code}).ToList();
  return query.Where(x=>names.Contains(x.Department));
 }
 public static async Task<bool> CanAccessAsync(Guid employeeId, ClaimsPrincipal user, PayrollDbContext db, CancellationToken ct) { if(user.IsInRole("SystemAdmin")) return await db.Employees.AnyAsync(x=>x.Id==employeeId,ct); var q=await ApplyAsync(db.Employees,user,db,ct); return await q.AnyAsync(x=>x.Id==employeeId,ct); }
}
