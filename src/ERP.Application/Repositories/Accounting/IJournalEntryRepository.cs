using ERP.Application.Common.Models;
using ERP.Domain.Entities.Accounting;

namespace ERP.Application.Repositories.Accounting;

public interface IJournalEntryRepository : IGenericRepository<JournalEntry>
{
    /// <summary>The entry with its lines (and each line's account) and the entries that reverse it. Not tracked.</summary>
    Task<JournalEntry?> GetWithLinesAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The entry with its lines and their accounts, tracked so it can be changed and saved.</summary>
    Task<JournalEntry?> GetWithLinesForUpdateAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PaginatedList<JournalEntrySummaryRow>> GetSummariesAsync(
        JournalEntryFilter filter,
        CancellationToken cancellationToken = default);

    /// <summary>The accounts with these ids (the ones that exist), not tracked.</summary>
    Task<IReadOnlyList<Account>> GetAccountsAsync(
        IReadOnlyCollection<Guid> accountIds,
        CancellationToken cancellationToken = default);

    /// <summary>Takes the next number from the database sequence, formatted like JE-000001.</summary>
    Task<string> GetNextEntryNumberAsync(CancellationToken cancellationToken = default);

    /// <summary>The invoice number, payment reference or expense reference of the source, or null if it cannot be found.</summary>
    Task<string?> GetSourceDisplayReferenceAsync(
        string sourceType,
        Guid sourceId,
        CancellationToken cancellationToken = default);

    void AddLine(JournalEntryLine line);

    void RemoveLine(JournalEntryLine line);

    /// <summary>Marks the entry and all its lines for deletion.</summary>
    void RemoveWithLines(JournalEntry entry);
}
