namespace ERP.Application.DTOs.Accounting;

public sealed class GetLedgerQueryDto
{
    public const int DefaultPageSize = 20;
    public const int MaximumPageSize = 100;

    /// <summary>Start of the period (entry date, included). Required.</summary>
    public DateOnly? From { get; init; }

    /// <summary>End of the period (entry date, included). Required.</summary>
    public DateOnly? To { get; init; }

    /// <summary>Invoice, Payment, Expense or Manual. Only changes which lines are listed; the balances stay those of the account.</summary>
    public string? SourceType { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = DefaultPageSize;

    /// <summary>asc (oldest first, the default) or desc.</summary>
    public string SortDirection { get; init; } = "asc";
}
