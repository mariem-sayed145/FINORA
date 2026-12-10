using ERP.Domain.Entities.Organization;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Seeding;

public sealed class EmployeeSeeding : IEntitySeeding
{
    public async Task SeedAsync(
        FinoraDbContext context,
        CancellationToken cancellationToken = default)
    {
        var rows = await JsonSeedReader.ReadAsync<EmployeeSeedRow>(
            "employees.json",
            cancellationToken);

        // Include soft-deleted employees to avoid unique-key conflicts.
        var existingEmployees = await context.Employees
            .IgnoreQueryFilters()
            .ToListAsync(cancellationToken);

        var employeesByNumber = existingEmployees.ToDictionary(
            e => e.EmployeeNumber,
            StringComparer.OrdinalIgnoreCase);

        var departments = await context.Departments
            .ToDictionaryAsync(
                d => d.Code,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);

        var newEmployees = new Dictionary<string, Employee>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows)
        {
            if (employeesByNumber.ContainsKey(row.EmployeeNumber))
                continue;

            if (!departments.TryGetValue(row.DepartmentCode, out var department))
            {
                throw new InvalidOperationException(
                    $"Department '{row.DepartmentCode}' was not found.");
            }

            var employee = new Employee
            {
                Id = row.Id,
                EmployeeNumber = row.EmployeeNumber,
                FirstName = row.FirstName,
                LastName = row.LastName,
                Email = row.Email,
                PhoneNumber = row.PhoneNumber,
                JobTitle = row.JobTitle,
                HireDate = DateOnly.Parse(row.HireDate),
                DepartmentId = department.Id,
                IsActive = true,
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow
            };

            context.Employees.Add(employee);

            employeesByNumber.Add(row.EmployeeNumber, employee);
            newEmployees.Add(row.EmployeeNumber, employee);
        }

        // Resolve manager relationships after all employees are loaded.
        foreach (var row in rows)
        {
            if (row.ManagerNumber is null)
                continue;

            if (!newEmployees.TryGetValue(row.EmployeeNumber, out var employee))
                continue;

            if (!employeesByNumber.TryGetValue(
                    row.ManagerNumber,
                    out var manager))
            {
                throw new InvalidOperationException(
                    $"Manager '{row.ManagerNumber}' was not found.");
            }

            employee.ManagerId = manager.Id;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private sealed record EmployeeSeedRow(
        Guid Id,
        string EmployeeNumber,
        string FirstName,
        string LastName,
        string Email,
        string? PhoneNumber,
        string? JobTitle,
        string HireDate,
        string DepartmentCode,
        string? ManagerNumber);
}