namespace ERP.Application.DTOs.Reports;

public sealed class CashFlowReportDto
{
    public DateOnly From { get; init; }
    public DateOnly To { get; init; }
    public decimal Inflow { get; init; }
    public decimal Outflow { get; init; }
    public decimal Net { get; init; }
    public IReadOnlyList<CashFlowPointDto> Series { get; init; } = [];
    public ReportMetaDto Meta { get; init; } = new();
}

public sealed class CashFlowPointDto
{
    /// <summary>"2026-09" for months, or the Monday of the week ("2026-09-14") for weeks.</summary>
    public string Period { get; init; } = string.Empty;
    public decimal Inflow { get; init; }
    public decimal Outflow { get; init; }
    public decimal Net { get; init; }
}
