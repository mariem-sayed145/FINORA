namespace ERP.Application.DTOs.BackgroundProcessing;

/// <summary>
/// Query parameters accepted by <c>GET /api/v1/jobs</c> (endpoint E191).
/// </summary>
public sealed class GetJobsQueryDto
{
    /// <summary>Maximum allowed page size.</summary>
    public const int MaximumPageSize = 100;

    /// <summary>Filter by job type.</summary>
    public string? Type { get; set; }

    /// <summary>Filter by status using the API lifecycle names.</summary>
    public string? Status { get; set; }

    /// <summary>Inclusive lower bound on the creation date.</summary>
    public DateTime? CreatedFrom { get; set; }

    /// <summary>Inclusive upper bound on the creation date.</summary>
    public DateTime? CreatedTo { get; set; }

    /// <summary>Sort field. Supported values: <c>createdAt</c>, <c>status</c>. Defaults to newest first.</summary>
    public string SortBy { get; set; } = "createdAt";

    /// <summary>When true, results are returned in descending order. Defaults to true.</summary>
    public bool Descending { get; set; } = true;

    /// <summary>One-based page number. Defaults to 1.</summary>
    public int PageNumber { get; set; } = 1;

    /// <summary>Items per page. Defaults to 10 and must not exceed <see cref="MaximumPageSize"/>.</summary>
    public int PageSize { get; set; } = 10;
}
