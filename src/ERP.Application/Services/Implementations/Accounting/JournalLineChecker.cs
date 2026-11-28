using ERP.Application.Common.Errors;
using ERP.Application.Repositories.Accounting;

namespace ERP.Application.Services.Implementations.Accounting;

/// <summary>The line checks of E153, E155, E161 and E162: amounts first, then that the accounts exist and are active.</summary>
internal static class JournalLineChecker
{
    /// <returns>An error code, or null when every line is acceptable.</returns>
    public static async Task<string?> CheckAsync(
        IJournalEntryRepository repository,
        IReadOnlyCollection<(Guid AccountId, decimal Debit, decimal Credit)> lines,
        CancellationToken cancellationToken)
    {
        if (lines.Any(line => !JournalEntryCalculator.IsValidAmounts(line.Debit, line.Credit)))
            return JournalEntryErrors.InvalidLine;

        var accountIds = lines.Select(line => line.AccountId).Distinct().ToList();
        var accounts = await repository.GetAccountsAsync(accountIds, cancellationToken);

        if (accounts.Count != accountIds.Count)
            return JournalEntryErrors.AccountNotFound;

        if (accounts.Any(account => !account.IsActive))
            return JournalEntryErrors.AccountInactive;

        return null;
    }
}
