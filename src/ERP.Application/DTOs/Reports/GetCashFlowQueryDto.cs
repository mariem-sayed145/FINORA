namespace ERP.Application.DTOs.Reports;

public sealed class GetCashFlowQueryDto
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }

    /// <summary>Month (default) or Week.</summary>
    public string? GroupBy { get; init; }
}
