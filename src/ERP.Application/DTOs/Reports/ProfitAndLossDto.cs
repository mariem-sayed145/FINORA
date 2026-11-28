namespace ERP.Application.DTOs.Reports;

public sealed class ProfitAndLossDto
{
    public DateOnly From { get; init; }
    public DateOnly To { get; init; }
    public decimal RevenueTotal { get; init; }
    public decimal ExpenseTotal { get; init; }
    public decimal NetProfit { get; init; }
    public IReadOnlyList<ProfitAndLossLineDto> RevenueLines { get; init; } = [];
    public IReadOnlyList<ProfitAndLossLineDto> ExpenseLines { get; init; } = [];
    public ReportMetaDto Meta { get; init; } = new();
}

public sealed class ProfitAndLossLineDto
{
    public Guid AccountId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public decimal Amount { get; init; }
}
