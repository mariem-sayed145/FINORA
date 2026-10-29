using ERP.Domain.Entities.Expenses;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Seeding;

public sealed class ExpenseCategorySeeding : IEntitySeeding
{
    public async Task SeedAsync(FinoraDbContext context, CancellationToken cancellationToken = default)
    {
        var rows = await JsonSeedReader.ReadAsync<ExpenseCategorySeedRow>("expense-categories.json", cancellationToken);
        var existingCodes = await context.ExpenseCategories
            .IgnoreQueryFilters()
            .Select(category => category.Code)
            .ToListAsync(cancellationToken);
        var codeSet = existingCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows)
        {
            if (!codeSet.Add(row.Code))
                continue;

            context.ExpenseCategories.Add(new ExpenseCategory
            {
                Id = row.Id,
                Code = row.Code,
                Name = row.Name,
                Description = row.Description,
                IsActive = row.IsActive,
                CreatedAt = DateTime.UtcNow
            });
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private sealed record ExpenseCategorySeedRow(
        Guid Id,
        string Code,
        string Name,
        string? Description,
        bool IsActive);
}
