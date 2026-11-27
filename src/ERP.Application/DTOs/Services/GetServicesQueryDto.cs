namespace ERP.Application.DTOs.Services;

public sealed class GetServicesQueryDto
{
    public string? Category { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }

    public string SortBy { get; set; } = "name";
    public bool Descending { get; set; }

    public const int MaximumPageSize = 100;

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}