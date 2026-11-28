namespace ERP.Application.DTOs.Accounting;

/// <summary>
/// The movements of one account in a period. Balances are debit minus credit, so a positive number is a debit
/// balance and a negative number is a credit balance.
/// </summary>
public sealed class LedgerDto
{
    public Guid AccountId { get; init; }
    public string AccountCode { get; init; } = string.Empty;
    public string AccountName { get; init; } = string.Empty;
    public DateOnly From { get; init; }
    public DateOnly To { get; init; }

    /// <summary>Balance before the first day of the period.</summary>
    public decimal OpeningBalance { get; init; }

    /// <summary>Totals of every line in the period, not only the lines of this page.</summary>
    public decimal TotalDebit { get; init; }
    public decimal TotalCredit { get; init; }

    /// <summary>OpeningBalance + TotalDebit - TotalCredit.</summary>
    public decimal ClosingBalance { get; init; }

    public IReadOnlyList<LedgerLineDto> Lines { get; init; } = [];

    public int Page { get; init; }
    public int PageSize { get; init; }

    /// <summary>Number of lines that match the filters.</summary>
    public int TotalCount { get; init; }
    public int TotalPages { get; init; }
}
