namespace ERP.Application.DTOs.Reports;

public sealed class GetFinancialKpisQueryDto
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
}
