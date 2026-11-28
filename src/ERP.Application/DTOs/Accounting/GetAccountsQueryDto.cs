namespace ERP.Application.DTOs.Accounting;

public sealed class GetAccountsQueryDto
{
    public const int DefaultPageSize = 20;
    public const int MaximumPageSize = 100;

    public string? Type { get; init; }
    public bool? IsActive { get; init; }
    public Guid? ParentId { get; init; }

    /// <summary>Matches part of the code or the name.</summary>
    public string? Search { get; init; }

    /// <summary>code, name or type.</summary>
    public string SortBy { get; init; } = "code";

    /// <summary>asc or desc.</summary>
    public string SortDirection { get; init; } = "asc";

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = DefaultPageSize;
}
