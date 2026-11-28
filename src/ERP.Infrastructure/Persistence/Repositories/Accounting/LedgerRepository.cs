using ERP.Application.Common;
using ERP.Application.Repositories.Accounting;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories.Accounting;

public class LedgerRepository : ILedgerRepository
{
    private readonly FinoraDbContext _context;

    public LedgerRepository(FinoraDbContext context)
    {
        _context = context;
    }

    public Task<LedgerAccountRow?> GetAccountAsync(Guid accountId, CancellationToken cancellationToken = default) =>
        _context.Accounts
            .AsNoTracking()
            .Where(account => account.Id == accountId)
            .Select(account => new LedgerAccountRow(account.Id, account.Code, account.Name, account.AccountType))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<decimal> GetNetBeforeAsync(
        Guid accountId,
        DateOnly before,
        CancellationToken cancellationToken = default)
    {
        var statuses = LedgerRules.EffectiveEntryStatuses;

        var lines = _context.JournalEntryLines
            .AsNoTracking()
            .Where(line =>
                line.AccountId == accountId &&
                line.JournalEntry.EntryDate < before &&
                statuses.Contains(line.JournalEntry.Status));

        var debit = await lines.SumAsync(line => line.Debit, cancellationToken);
        var credit = await lines.SumAsync(line => line.Credit, cancellationToken);

        return debit - credit;
    }

    public async Task<IReadOnlyList<LedgerLineRow>> GetLinesAsync(
        Guid accountId,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
    {
        var statuses = LedgerRules.EffectiveEntryStatuses;

        return await _context.JournalEntryLines
            .AsNoTracking()
            .Where(line =>
                line.AccountId == accountId &&
                line.JournalEntry.EntryDate >= from &&
                line.JournalEntry.EntryDate <= to &&
                statuses.Contains(line.JournalEntry.Status))
            .OrderBy(line => line.JournalEntry.EntryDate)
            .ThenBy(line => line.JournalEntry.EntryNumber)
            .ThenBy(line => line.LineNumber)
            .ThenBy(line => line.Id)
            .Select(line => new LedgerLineRow(
                line.JournalEntryId,
                line.JournalEntry.EntryNumber,
                line.JournalEntry.EntryDate,
                line.LineNumber,
                line.Id,
                line.Debit,
                line.Credit,
                line.Description ?? line.JournalEntry.Description,
                line.JournalEntry.SourceType,
                line.JournalEntry.SourceId))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AccountBalanceRow>> GetBalancesAsync(
        DateOnly asOf,
        string? accountType,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var accounts = await _context.Accounts
            .AsNoTracking()
            .Where(account =>
                (accountType == null || account.AccountType == accountType) &&
                (isActive == null || account.IsActive == isActive))
            .Select(account => new { account.Id, account.Code, account.Name, account.AccountType })
            .ToListAsync(cancellationToken);

        var totals = await TotalsAsync(asOf, accountId: null, cancellationToken);

        return accounts
            .Select(account =>
            {
                totals.TryGetValue(account.Id, out var sum);
                return new AccountBalanceRow(
                    account.Id, account.Code, account.Name, account.AccountType, sum.Debit, sum.Credit);
            })
            .ToList();
    }

    public async Task<AccountBalanceRow?> GetBalanceAsync(
        Guid accountId,
        DateOnly asOf,
        CancellationToken cancellationToken = default)
    {
        var account = await GetAccountAsync(accountId, cancellationToken);
        if (account is null)
            return null;

        var totals = await TotalsAsync(asOf, accountId, cancellationToken);
        totals.TryGetValue(accountId, out var sum);

        return new AccountBalanceRow(account.Id, account.Code, account.Name, account.Type, sum.Debit, sum.Credit);
    }

    public Task<bool> ActiveAccountExistsAsync(string code, CancellationToken cancellationToken = default) =>
        _context.Accounts
            .AsNoTracking()
            .AnyAsync(account => account.Code == code && account.IsActive, cancellationToken);

    private async Task<Dictionary<Guid, (decimal Debit, decimal Credit)>> TotalsAsync(
        DateOnly asOf,
        Guid? accountId,
        CancellationToken cancellationToken)
    {
        var statuses = LedgerRules.EffectiveEntryStatuses;

        var rows = await _context.JournalEntryLines
            .AsNoTracking()
            .Where(line =>
                (accountId == null || line.AccountId == accountId) &&
                line.JournalEntry.EntryDate <= asOf &&
                statuses.Contains(line.JournalEntry.Status))
            .GroupBy(line => line.AccountId)
            .Select(group => new
            {
                AccountId = group.Key,
                Debit = group.Sum(line => line.Debit),
                Credit = group.Sum(line => line.Credit)
            })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(row => row.AccountId, row => (row.Debit, row.Credit));
    }
}
