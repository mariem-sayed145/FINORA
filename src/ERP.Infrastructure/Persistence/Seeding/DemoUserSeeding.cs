using ERP.Application.Abstractions.Identity;
using ERP.Infrastructure.Identity;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Seeding;

public sealed class DemoUserSeeding : IEntitySeeding
{
    private readonly UserManager<ApplicationUser> _userManager;

    public DemoUserSeeding(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task SeedAsync(
        FinoraDbContext context,
        CancellationToken cancellationToken = default)
    {
        var rows = await JsonSeedReader.ReadAsync<DemoUserSeedRow>(
            "demo-users.json",
            cancellationToken);

        var employees = await context.Employees
            .IgnoreQueryFilters()
            .ToDictionaryAsync(
                e => e.EmployeeNumber,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);

        foreach (var row in rows)
        {
            if (!employees.TryGetValue(row.EmployeeNumber, out var employee))
            {
                throw new InvalidOperationException(
                    $"Employee '{row.EmployeeNumber}' was not found.");
            }

            var existing = await _userManager.FindByEmailAsync(row.Email);

            if (existing is not null)
            {
                // Do not modify an existing account or its assigned roles.
                // Only complete a partially created account with the same seed ID.
                if (existing.Id != row.Id)
                    continue;

                var existingRoles = await _userManager.GetRolesAsync(existing);

                if (existingRoles.Count == 0)
                {
                    var roleResult = await _userManager.AddToRoleAsync(
                        existing,
                        row.Role);

                    if (!roleResult.Succeeded)
                    {
                        throw new InvalidOperationException(
                            $"Could not assign role '{row.Role}': " +
                            string.Join(", ", roleResult.Errors.Select(e => e.Description)));
                    }
                }

                continue;
            }

            var user = new ApplicationUser
            {
                Id = row.Id,
                UserName = row.Email,
                Email = row.Email,
                EmailConfirmed = true,
                EmployeeId = employee.Id,
                Status = "Active",
                MustChangePassword = true,
                LockoutEnabled = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(
                user,
                row.Password);

            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not create demo user '{row.Email}': " +
                    string.Join(", ", createResult.Errors.Select(e => e.Description)));
            }

            var roleResultNew = await _userManager.AddToRoleAsync(
                user,
                row.Role);

            if (!roleResultNew.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not assign role '{row.Role}': " +
                    string.Join(", ", roleResultNew.Errors.Select(e => e.Description)));
            }
        }
    }

    private sealed record DemoUserSeedRow(
        Guid Id,
        string EmployeeNumber,
        string Email,
        string Password,
        string Role);
}