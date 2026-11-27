namespace ERP.Application.DTOs.Accounting;

public sealed class GetAccountBalanceQueryDto
{
    /// <summary>Balance up to and including this date. Today (UTC) when it is not sent.</summary>
    public DateOnly? AsOfDate { get; init; }
}
