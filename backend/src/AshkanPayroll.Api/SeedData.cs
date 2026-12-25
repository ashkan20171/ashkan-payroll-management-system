using AshkanPayroll.Domain;
using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace AshkanPayroll.Api;
public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services, IWebHostEnvironment environment, IConfiguration configuration)
    {
        await using var scope = services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<PayrollDbContext>();
        if (environment.IsDevelopment()) await db.Database.EnsureCreatedAsync();
        else await db.Database.MigrateAsync();
        var roles = new[] { "SystemAdmin", "HR", "Payroll", "Viewer" }; var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var role in roles) if (!await roleManager.RoleExistsAsync(role)) await roleManager.CreateAsync(new IdentityRole<Guid>(role));
        if (!await db.Departments.AnyAsync()) { db.Departments.AddRange(new Department { Code="HR", Name="Human Resources" }, new Department { Code="FIN", Name="Finance" }, new Department { Code="IT", Name="Information Technology" }); await db.SaveChangesAsync(); }
        {
            var email = configuration["BootstrapAdmin:Email"] ?? "admin@ashkan.app"; var password = configuration["BootstrapAdmin:Password"];
            if (string.IsNullOrWhiteSpace(password)) return;
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>(); var user = await users.FindByEmailAsync(email);
            if (user is null) { user = new AppUser { UserName=email, Email=email, EmailConfirmed=true, DisplayName="System Administrator" }; var result = await users.CreateAsync(user, password); if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description))); await users.AddToRoleAsync(user, "SystemAdmin"); }
        }
    }
}
