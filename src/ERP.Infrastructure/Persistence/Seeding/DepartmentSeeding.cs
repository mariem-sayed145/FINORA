using ERP.Domain.Entities.Organization;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Seeding;

public sealed class DepartmentSeeding : IEntitySeeding
{
    public async Task SeedAsync(
        FinoraDbContext context,
        CancellationToken cancellationToken = default)
    {
        var rows = await JsonSeedReader.ReadAsync<DepartmentSeedRow>(
            "departments.json",
            cancellationToken);

        var existingDepartments = await context.Departments
            .ToListAsync(cancellationToken);

        var byCode = existingDepartments.ToDictionary(
            department => department.Code,
            StringComparer.OrdinalIgnoreCase);

        var newDepartments = new Dictionary<string, Department>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows)
        {
            if (byCode.ContainsKey(row.Code))
                continue;

            var department = new Department
            {
                Id = row.Id,
                Code = row.Code,
                Name = row.Name,
                Description = row.Description,
                IsActive = row.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            context.Departments.Add(department);

            byCode.Add(row.Code, department);
            newDepartments.Add(row.Code, department);
        }

        foreach (var row in rows)
        {
            if (!newDepartments.TryGetValue(row.Code, out var department))
                continue;

            if (row.ParentCode is null)
                continue;

            if (!byCode.TryGetValue(row.ParentCode, out var parent))
            {
                throw new InvalidOperationException(
                    $"Parent department '{row.ParentCode}' for '{row.Code}' was not found.");
            }

            department.ParentDepartment = parent;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private sealed record DepartmentSeedRow(
        Guid Id,
        string Code,
        string Name,
        string? Description,
        bool IsActive,
        string? ParentCode);
}