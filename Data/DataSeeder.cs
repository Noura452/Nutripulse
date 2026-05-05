using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NutriPulse.Constants;
using NutriPulse.Models;

namespace NutriPulse.Data;

public sealed class DataSeeder
{
    private const string AdminEmail = "admin@nutripulse.local";
    private const string AdminUserName = "admin";
    private const string AdminPassword = "Admin@12345";

    private const string UserEmail = "user@nutripulse.local";
    private const string UserUserName = "user";
    private const string UserPassword = "User@12345";

    private readonly ApplicationDbContext _dbContext;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;

    public DataSeeder(
        ApplicationDbContext dbContext,
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _roleManager = roleManager;
        _userManager = userManager;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await EnsureDatabaseReadyAsync(cancellationToken);
        await SeedRolesAsync();
        await SeedUsersAsync();
    }

    private async Task EnsureDatabaseReadyAsync(CancellationToken cancellationToken)
    {
        var hasMigrations = _dbContext.Database.GetMigrations().Any();

        if (hasMigrations)
        {
            await _dbContext.Database.MigrateAsync(cancellationToken);
            return;
        }

        await _dbContext.Database.EnsureCreatedAsync(cancellationToken);
    }

    private async Task SeedRolesAsync()
    {
        foreach (var roleName in AppRoles.All)
        {
            if (await _roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var createRoleResult = await _roleManager.CreateAsync(new IdentityRole(roleName));
            EnsureSucceeded(createRoleResult, $"creating role '{roleName}'");
        }
    }

    private async Task SeedUsersAsync()
    {
        await SeedUserAsync(
            email: AdminEmail,
            userName: AdminUserName,
            age: 30,
            password: AdminPassword,
            roles: [AppRoles.Admin, AppRoles.User]);

        await SeedUserAsync(
            email: UserEmail,
            userName: UserUserName,
            age: 24,
            password: UserPassword,
            roles: [AppRoles.User]);
    }

    private async Task SeedUserAsync(
        string email,
        string userName,
        int age,
        string password,
        IReadOnlyCollection<string> roles)
    {
        var existingUser = await _userManager.FindByEmailAsync(email);

        if (existingUser is null)
        {
            existingUser = new ApplicationUser
            {
                UserName = userName,
                Email = email,
                EmailConfirmed = true,
                Age = age
            };

            var createUserResult = await _userManager.CreateAsync(existingUser, password);
            EnsureSucceeded(createUserResult, $"creating user '{email}'");
        }

        foreach (var role in roles)
        {
            if (await _userManager.IsInRoleAsync(existingUser, role))
            {
                continue;
            }

            var addRoleResult = await _userManager.AddToRoleAsync(existingUser, role);
            EnsureSucceeded(addRoleResult, $"assigning role '{role}' to user '{email}'");
        }
    }

    private void EnsureSucceeded(IdentityResult result, string operationDescription)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = string.Join("; ", result.Errors.Select(error => error.Description));
        throw new InvalidOperationException($"Data seeding failed while {operationDescription}. {errors}");
    }
}
