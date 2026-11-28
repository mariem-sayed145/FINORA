namespace ERP.Application.DTOs.Expenses;

/// <summary>
/// Query parameters accepted by <c>GET /api/v1/expense-categories</c> (endpoint E135).
/// </summary>
public sealed class GetExpenseCategoriesQueryDto
{
    /// <summary>Maximum allowed page size.</summary>
    public const int MaximumPageSize = 100;

    /// <summary>Filter by active state: <c>active</c> or <c>inactive</c>. Omitted returns both.</summary>
    public string? Status { get; set; }

    /// <summary>Text match over code and name.</summary>
    public string? Search { get; set; }

    /// <summary>Sort field. Supported values: <c>name</c>, <c>code</c>. Defaults to <c>name</c>.</summary>
    public string SortBy { get; set; } = "name";

    /// <summary>When true, results are returned in descending order.</summary>
    public bool Descending { get; set; }

    /// <summary>One-based page number. Defaults to 1.</summary>
    public int PageNumber { get; set; } = 1;

    /// <summary>Items per page. Defaults to 10 and must not exceed <see cref="MaximumPageSize"/>.</summary>
    public int PageSize { get; set; } = 10;
}
