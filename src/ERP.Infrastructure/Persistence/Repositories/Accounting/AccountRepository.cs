using ERP.Application.Common;
using ERP.Application.Repositories.Accounting;
using ERP.Domain.Entities.Accounting;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories.Accounting;

public class AccountRepository : GenericRepository<Account>, IAccountRepository
{
    private readonly FinoraDbContext _context;

    public AccountRepository(FinoraDbContext context) : base(context)
    {
        _context = context;
    }

    public Task<bool> HasPostedLinesAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        var statuses = LedgerRules.EffectiveEntryStatuses;
        return _context.JournalEntryLines
            .AsNoTracking()
            .AnyAsync(
                line => line.AccountId == accountId && statuses.Contains(line.JournalEntry.Status),
                cancellationToken);
    }

    public Task<bool> HasDraftLinesAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        return _context.JournalEntryLines
            .AsNoTracking()
            .AnyAsync(
                line => line.AccountId == accountId && line.JournalEntry.Status == JournalEntryStatuses.Draft,
                cancellationToken);
    }

    public async Task<bool> WouldCreateCycleAsync(
        Guid accountId,
        Guid newParentId,
        CancellationToken cancellationToken = default)
    {
        // Walk up from the proposed parent. If the walk reaches the account, the new link would close a loop.
        // The depth guard stops the walk if bad data already contains a loop.
        Guid? current = newParentId;
        for (var depth = 0; current is not null && depth < 1000; depth++)
        {
            if (current == accountId)
                return true;

            var id = current.Value;
            current = await _context.Accounts
                .AsNoTracking()
                .Where(account => account.Id == id)
                .Select(account => account.ParentAccountId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return false;
    }
}
