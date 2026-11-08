using ERP.Domain.Enums;

namespace ERP.Application.DTOs.Services;

public sealed class GetContractsQueryDto
{
    public Guid? ClientId { get; set; }
    public ContractStatus? Status { get; set; }
    public Guid? OwnerId { get; set; }
    public DateOnly? StartFrom { get; set; }
    public DateOnly? StartTo { get; set; }
    public DateOnly? EndFrom { get; set; }
    public DateOnly? EndTo { get; set; }
    public Guid? ServiceId { get; set; }
    public string? Search { get; set; }

    public string SortBy { get; set; } = "createdAt";
    public bool Descending { get; set; } = true;

    public const int MaximumPageSize = 100;
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
