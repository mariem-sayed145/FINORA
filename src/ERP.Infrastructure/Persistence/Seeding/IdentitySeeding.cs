using ERP.Infrastructure.Identity;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Infrastructure.Persistence.Seeding;

public class IdentitySeeding : IEntitySeeding
{
    private readonly IServiceProvider _serviceProvider;

    public IdentitySeeding(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task SeedAsync(FinoraDbContext context, CancellationToken cancellationToken = default)
    {
        var roleManager = _serviceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = _serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await SeedRolesAsync(roleManager);
        await SeedPermissionsAsync(context, cancellationToken);
        await SeedRolePermissionsAsync(context, roleManager, cancellationToken);
        await SeedAdminUserAsync(userManager);
    }

    private static async Task SeedRolesAsync(RoleManager<ApplicationRole> roleManager)
    {
        var roles = new[]
        {
            new ApplicationRole
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111101"),
                Name = "Admin",
                NormalizedName = "ADMIN",
                Description = "System administrator",
                IsSystemRole = true,
                CreatedAt = DateTime.UtcNow
            },
            new ApplicationRole
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111102"),
                Name = "Management",
                NormalizedName = "MANAGEMENT",
                Description = "CEO / Management",
                IsSystemRole = true,
                CreatedAt = DateTime.UtcNow
            },
            new ApplicationRole
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111103"),
                Name = "Finance",
                NormalizedName = "FINANCE",
                Description = "Finance team",
                IsSystemRole = true,
                CreatedAt = DateTime.UtcNow
            },
            new ApplicationRole
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111104"),
                Name = "HR",
                NormalizedName = "HR",
                Description = "Human resources",
                IsSystemRole = true,
                CreatedAt = DateTime.UtcNow
            },
            new ApplicationRole
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111105"),
                Name = "Sales",
                NormalizedName = "SALES",
                Description = "Sales team",
                IsSystemRole = true,
                CreatedAt = DateTime.UtcNow
            },
            new ApplicationRole
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111106"),
                Name = "Manager",
                NormalizedName = "MANAGER",
                Description = "Department manager",
                IsSystemRole = true,
                CreatedAt = DateTime.UtcNow
            },
            new ApplicationRole
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111107"),
                Name = "Employee",
                NormalizedName = "EMPLOYEE",
                Description = "Regular employee",
                IsSystemRole = true,
                CreatedAt = DateTime.UtcNow
            }
        };

        foreach (var role in roles)
        {
            if (await roleManager.RoleExistsAsync(role.Name!))
                continue;

            var result = await roleManager.CreateAsync(role);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to seed role '{role.Name}': " +
                    string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }
    }

    private static async Task SeedPermissionsAsync(
        FinoraDbContext context,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var permissions = new List<Permission>
        {
            // Identity
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222201"), Code = "Identity.Users.Read", Name = "View Users", Module = "Identity", CreatedAt = now },
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222202"), Code = "Identity.Users.Create", Name = "Create Users", Module = "Identity", CreatedAt = now },
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222203"), Code = "Identity.Users.Update", Name = "Update Users", Module = "Identity", CreatedAt = now },
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222204"), Code = "Identity.Users.Deactivate", Name = "Deactivate Users", Module = "Identity", CreatedAt = now },
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222205"), Code = "Identity.Roles.Read", Name = "View Roles", Module = "Identity", CreatedAt = now },
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222206"), Code = "Identity.Roles.Manage", Name = "Manage Roles", Module = "Identity", CreatedAt = now },
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222207"), Code = "Identity.Permissions.Read", Name = "View Permissions", Module = "Identity", CreatedAt = now },
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222208"), Code = "Identity.Permissions.Assign", Name = "Assign Permissions", Module = "Identity", CreatedAt = now },

            // Organization
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222301"), Code = "Organization.Departments.Read", Name = "View Departments", Module = "Organization", CreatedAt = now },
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222302"), Code = "Organization.Departments.Create", Name = "Create Departments", Module = "Organization", CreatedAt = now },
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222303"), Code = "Organization.Departments.Update", Name = "Update Departments", Module = "Organization", CreatedAt = now },
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222304"), Code = "Organization.Departments.Activate", Name = "Activate/Deactivate Departments", Module = "Organization", CreatedAt = now },
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222305"), Code = "Organization.Employees.Read", Name = "View Employees", Module = "Organization", CreatedAt = now },
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222306"), Code = "Organization.Employees.Create", Name = "Create Employees", Module = "Organization", CreatedAt = now },
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222307"), Code = "Organization.Employees.Update", Name = "Update Employees", Module = "Organization", CreatedAt = now },
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222308"), Code = "Organization.Employees.Activate", Name = "Activate/Deactivate Employees", Module = "Organization", CreatedAt = now }
        };

        var existingCodes = await context.Permissions
            .Select(p => p.Code)
            .ToListAsync(cancellationToken);

        var newPermissions = permissions
            .Where(p => !existingCodes.Contains(p.Code))
            .ToList();

        if (newPermissions.Count > 0)
        {
            await context.Permissions.AddRangeAsync(newPermissions, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task SeedRolePermissionsAsync(
        FinoraDbContext context,
        RoleManager<ApplicationRole> roleManager,
        CancellationToken cancellationToken)
    {
        var adminRole = await roleManager.FindByNameAsync("Admin");
        if (adminRole is null)
            return;

        var allPermissionIds = await context.Permissions
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);

        var existingPermissionIds = await context.RolePermissions
            .Where(rp => rp.RoleId == adminRole.Id)
            .Select(rp => rp.PermissionId)
            .ToListAsync(cancellationToken);

        var missing = allPermissionIds
            .Except(existingPermissionIds)
            .Select(permissionId => new RolePermission
            {
                RoleId = adminRole.Id,
                PermissionId = permissionId
            })
            .ToList();

        if (missing.Count > 0)
        {
            await context.RolePermissions.AddRangeAsync(missing, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task SeedAdminUserAsync(UserManager<ApplicationUser> userManager)
    {
        const string adminEmail = "admin@finora.local";
        const string adminPassword = "Admin@12345"; // للتطوير فقط

        var existing = await userManager.FindByEmailAsync(adminEmail);

        if (existing is null)
        {
            var admin = new ApplicationUser
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333301"),
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                Status = "Active",
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await userManager.CreateAsync(admin, adminPassword);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to seed admin: " +
                    string.Join(", ", createResult.Errors.Select(e => e.Description)));
            }

            existing = admin;
        }

        // حتى لو المستخدم موجود، نتأكد إنه في Role Admin
        if (!await userManager.IsInRoleAsync(existing, "Admin"))
        {
            var roleResult = await userManager.AddToRoleAsync(existing, "Admin");
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to assign Admin role: " +
                    string.Join(", ", roleResult.Errors.Select(e => e.Description)));
            }
        }
    }
}