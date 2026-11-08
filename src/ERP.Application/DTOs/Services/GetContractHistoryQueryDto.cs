namespace ERP.Application.DTOs.Services;

public sealed class GetContractHistoryQueryDto
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public const int MaximumPageSize = 100;
}
