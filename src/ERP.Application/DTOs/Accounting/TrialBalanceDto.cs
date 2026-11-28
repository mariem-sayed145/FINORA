namespace ERP.Application.DTOs.Accounting;

public sealed class TrialBalanceDto
{
    /// <summary>The balance date (the end of the period when From/To were used).</summary>
    public DateOnly AsOfDate { get; init; }

    /// <summary>Start of the period when From/To were used; null for an as-of balance.</summary>
    public DateOnly? From { get; init; }

    public IReadOnlyList<TrialBalanceAccountDto> Accounts { get; init; } = [];
    public decimal TotalDebit { get; init; }
    public decimal TotalCredit { get; init; }
    public bool IsBalanced { get; init; }

    /// <summary>True when debits and credits differ: an integrity incident, never an error response.</summary>
    public bool IntegrityIncident { get; init; }
}

public sealed class TrialBalanceAccountDto
{
    public Guid AccountId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public decimal DebitBalance { get; init; }
    public decimal CreditBalance { get; init; }
}
