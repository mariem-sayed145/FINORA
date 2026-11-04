namespace ERP.Application.DTOs.CRM;

public sealed class GetCrmActivitiesQueryDto
{
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }

    public string SortBy { get; set; } = "createdAt";
    public bool Descending { get; set; } = true;

    public const int MaximumPageSize = 100;
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
