namespace ERP.Application.DTOs.Reports;

public sealed class ExpenseReportDto
{
    public DateOnly From { get; init; }
    public DateOnly To { get; init; }
    public decimal TotalExpenses { get; init; }
    public IReadOnlyList<ReportBreakdownItemDto> Breakdown { get; init; } = [];
    public ReportMetaDto Meta { get; init; } = new();
}
