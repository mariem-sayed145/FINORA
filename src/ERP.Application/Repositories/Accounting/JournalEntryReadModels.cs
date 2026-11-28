namespace ERP.Application.Repositories.Accounting;

/// <summary>What the journal entry list needs from the database. The totals are summed in SQL, so no lines are loaded.</summary>
public sealed record JournalEntrySummaryRow(
    Guid Id,
    string EntryNumber,
    DateOnly EntryDate,
    string? Reference,
    string? Description,
    string Status,
    string SourceType,
    Guid? SourceId,
    decimal TotalDebit,
    decimal TotalCredit,
    int LineCount,
    Guid? CreatedBy,
    DateTime? PostedAt,
    byte[] RowVersion);

/// <summary>Filters and paging of the journal entry list. Values are already validated and normalised by the service.</summary>
public sealed record JournalEntryFilter(
    string? Status,
    DateOnly? From,
    DateOnly? To,
    string? SourceType,
    Guid? SourceId,
    Guid? AccountId,
    Guid? CreatedBy,
    string? Search,
    string SortBy,
    bool Descending,
    int Page,
    int PageSize);
