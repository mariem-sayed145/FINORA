using ERP.Domain.Enums;

namespace ERP.Application.DTOs.CRM;

public class GetLeadsQueryDto
{
    public LeadStatus? Status { get; set; }
    public string? Source { get; set; }
    public Guid? OwnerId { get; set; }

    public DateTime? CreatedFrom { get; set; }
    public DateTime? CreatedTo { get; set; }

    public string? Search { get; set; }

    public string SortBy { get; set; } = "createdAt";
    public bool Descending { get; set; } = true;

    public const int MaximumPageSize = 100;

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
