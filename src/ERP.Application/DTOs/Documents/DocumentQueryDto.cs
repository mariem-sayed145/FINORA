namespace ERP.Application.DTOs.Documents;

public sealed class DocumentQueryDto
{
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }

    public string? Category { get; set; }
    public Guid? UploadedBy { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public string? Search { get; set; }

    public string SortBy { get; set; } = "uploadedAt";
    public bool Descending { get; set; } = true;

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class DocumentPageDto
{
    public List<DocumentDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
}