namespace ERP.Application.DTOs.Accounting;

public sealed class GetAccountBalancesQueryDto
{
    public const int DefaultPageSize = 20;
    public const int MaximumPageSize = 100;

    /// <summary>Balances up to and including this date. Today (UTC) when it is not sent.</summary>
    public DateOnly? AsOfDate { get; init; }

    /// <summary>Asset, Liability, Equity, Revenue or Expense.</summary>
    public string? Type { get; init; }

    public bool? IsActive { get; init; }

    /// <summary>Accounts with no movement are hidden unless this is true.</summary>
    public bool IncludeZeroBalances { get; init; }

    /// <summary>code (default) or balance.</summary>
    public string SortBy { get; init; } = "code";

    /// <summary>asc or desc. When it is not sent, code sorts asc and balance sorts desc.</summary>
    public string? SortDirection { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = DefaultPageSize;
}
