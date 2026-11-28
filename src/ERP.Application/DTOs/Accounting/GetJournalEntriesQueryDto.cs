namespace ERP.Application.DTOs.Accounting;

public sealed class GetJournalEntriesQueryDto
{
    public const int DefaultPageSize = 20;
    public const int MaximumPageSize = 100;

    /// <summary>Draft, Posted or Reversed.</summary>
    public string? Status { get; init; }

    /// <summary>Entry date range, both ends included.</summary>
    public DateOnly? From { get; init; }

    public DateOnly? To { get; init; }

    /// <summary>Invoice, Payment, Expense or Manual.</summary>
    public string? SourceType { get; init; }

    public Guid? SourceId { get; init; }

    /// <summary>Only entries that have a line on this account.</summary>
    public Guid? AccountId { get; init; }

    public Guid? CreatedBy { get; init; }

    /// <summary>Matches part of the reference or the description.</summary>
    public string? Search { get; init; }

    /// <summary>entryDate, entryNumber, createdAt or status.</summary>
    public string SortBy { get; init; } = "entryDate";

    /// <summary>asc or desc.</summary>
    public string SortDirection { get; init; } = "asc";

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = DefaultPageSize;
}
