using ERP.Domain.Entities.Accounting;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Seeding;

public sealed class AccountSeeding : IEntitySeeding
{
    public async Task SeedAsync(FinoraDbContext context, CancellationToken cancellationToken = default)
    {
        var rows = await JsonSeedReader.ReadAsync<AccountSeedRow>("accounts.json", cancellationToken);
        var accounts = await context.Accounts.ToListAsync(cancellationToken);
        var byCode = accounts.ToDictionary(account => account.Code, StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows)
        {
            if (byCode.ContainsKey(row.Code))
                continue;

            var account = new Account
            {
                Id = row.Id,
                Code = row.Code,
                Name = row.Name,
                AccountType = row.AccountType,
                Description = row.Description,
                IsActive = row.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            if (row.ParentCode is not null)
            {
                if (!byCode.TryGetValue(row.ParentCode, out var parent))
                    throw new InvalidOperationException($"Parent account '{row.ParentCode}' for '{row.Code}' was not found.");

                account.ParentAccount = parent;
            }

            context.Accounts.Add(account);
            byCode.Add(account.Code, account);
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private sealed record AccountSeedRow(
        Guid Id,
        string Code,
        string Name,
        string AccountType,
        string? Description,
        bool IsActive,
        string? ParentCode);
}
