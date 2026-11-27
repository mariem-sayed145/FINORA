namespace ERP.Application.DTOs.Accounting;

/// <summary>Either AsOfDate, or From and To together. Shared by the trial-balance report (E176) and E168.</summary>
public sealed class GetTrialBalanceQueryDto
{
    public DateOnly? AsOfDate { get; init; }
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }

    /// <summary>Asset, Liability, Equity, Revenue or Expense.</summary>
    public string? Type { get; init; }

    public bool IncludeZeroBalances { get; init; }
}
