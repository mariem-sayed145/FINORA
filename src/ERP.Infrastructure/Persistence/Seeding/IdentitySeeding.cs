using ERP.Application.Common.Security;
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

        var existingCodes = (await context.Permissions
            .Select(p => p.Code)
            .ToListAsync(cancellationToken))
            .ToHashSet();

        var newPermissions = Permissions.Definitions
            .Where(d => !existingCodes.Contains(d.Code))
            .Select(d => new Permission
            {
                Id = d.Id,
                Code = d.Code,
                Name = d.Name,
                Module = d.Module,
                CreatedAt = now
            })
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
        // Additive only: grants missing from the default matrix are added, nothing is ever removed.
        foreach (var (roleName, codes) in RolePermissionMatrix.Defaults)
        {
            var role = await roleManager.FindByNameAsync(roleName);
            if (role is null)
                continue;

            var wantedCodes = codes.ToList();

            var wantedIds = await context.Permissions
                .Where(p => wantedCodes.Contains(p.Code))
                .Select(p => p.Id)
                .ToListAsync(cancellationToken);

            var existingIds = await context.RolePermissions
                .Where(rp => rp.RoleId == role.Id)
                .Select(rp => rp.PermissionId)
                .ToListAsync(cancellationToken);

            var missing = wantedIds
                .Except(existingIds)
                .Select(permissionId => new RolePermission
                {
                    RoleId = role.Id,
                    PermissionId = permissionId
                })
                .ToList();

            if (missing.Count > 0)
            {
                await context.RolePermissions.AddRangeAsync(missing, cancellationToken);
                await context.SaveChangesAsync(cancellationToken);
            }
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