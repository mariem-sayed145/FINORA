namespace ERP.Application.DTOs.Operations;

public sealed class GetAssignmentsQueryDto
{
    public Guid? ContractId { get; set; }
    public Guid? ManagerId { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }

    public DateOnly? StartFrom { get; set; }
    public DateOnly? StartTo { get; set; }

    public string SortBy { get; set; } = "createdAt";
    public bool Descending { get; set; } = true;

    public const int MaximumPageSize = 100;

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}