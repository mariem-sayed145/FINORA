namespace ERP.Application.DTOs.Accounting;

public sealed class AccountBalanceDto
{
    public Guid AccountId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public decimal DebitTotal { get; init; }
    public decimal CreditTotal { get; init; }

    /// <summary>The size of the balance, never negative. BalanceSide says which side it is on.</summary>
    public decimal Balance { get; init; }

    /// <summary>Debit or Credit. An account with no balance shows the normal side of its type.</summary>
    public string BalanceSide { get; init; } = string.Empty;

    public DateOnly AsOfDate { get; init; }
}
