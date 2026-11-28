namespace ERP.Application.Repositories.Accounting;

/// <summary>Read side of the ledger. Only entries in <c>LedgerRules.EffectiveEntryStatuses</c> are counted.</summary>
public interface ILedgerRepository
{
    Task<LedgerAccountRow?> GetAccountAsync(Guid accountId, CancellationToken cancellationToken = default);

    /// <summary>Debit minus credit of the account over all entries dated before the given day.</summary>
    Task<decimal> GetNetBeforeAsync(Guid accountId, DateOnly before, CancellationToken cancellationToken = default);

    /// <summary>
    /// Every line of the account in the period, oldest first (entry date, entry number, line number, line id).
    /// </summary>
    Task<IReadOnlyList<LedgerLineRow>> GetLinesAsync(
        Guid accountId,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default);

    /// <summary>Totals up to asOf for the accounts that match. Accounts without lines are included with zeros.</summary>
    Task<IReadOnlyList<AccountBalanceRow>> GetBalancesAsync(
        DateOnly asOf,
        string? accountType,
        bool? isActive,
        CancellationToken cancellationToken = default);

    Task<AccountBalanceRow?> GetBalanceAsync(Guid accountId, DateOnly asOf, CancellationToken cancellationToken = default);

    /// <summary>True when an active account with this code exists.</summary>
    Task<bool> ActiveAccountExistsAsync(string code, CancellationToken cancellationToken = default);
}
