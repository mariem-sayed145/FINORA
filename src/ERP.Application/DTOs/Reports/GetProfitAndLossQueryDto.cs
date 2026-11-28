namespace ERP.Application.DTOs.Reports;

public sealed class GetProfitAndLossQueryDto
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
}
