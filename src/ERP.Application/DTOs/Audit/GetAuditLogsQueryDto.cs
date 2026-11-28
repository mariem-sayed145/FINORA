namespace ERP.Application.DTOs.Audit;

/// <summary>
/// Query parameters accepted by <c>GET /api/v1/audit-logs</c> (endpoint E189).
/// </summary>
/// <remarks>
/// Only whitelisted filters defined by the API specification are exposed
/// (SRS-API-005). Free-text search on <c>oldValues</c>/<c>newValues</c> is not
/// supported by design.
/// </remarks>
public sealed class GetAuditLogsQueryDto
{
    /// <summary>Maximum allowed page size.</summary>
    public const int MaximumPageSize = 100;

    /// <summary>One-based page number. Defaults to 1.</summary>
    public int PageNumber { get; set; } = 1;

    /// <summary>Items per page. Defaults to 10 and must not exceed <see cref="MaximumPageSize"/>.</summary>
    public int PageSize { get; set; } = 10;

    /// <summary>Filter by the acting user identifier.</summary>
    public Guid? UserId { get; set; }

    /// <summary>Filter by affected entity type.</summary>
    public string? EntityType { get; set; }

    /// <summary>Filter by affected entity identifier.</summary>
    public string? EntityId { get; set; }

    /// <summary>Filter by action name.</summary>
    public string? Action { get; set; }

    /// <summary>Inclusive lower bound on <see cref="AuditLogDto.OccurredAt"/> (UTC).</summary>
    public DateTime? From { get; set; }

    /// <summary>Inclusive upper bound on <see cref="AuditLogDto.OccurredAt"/> (UTC).</summary>
    public DateTime? To { get; set; }

    /// <summary>Filter by correlation identifier.</summary>
    public string? CorrelationId { get; set; }

    /// <summary>Sort field. Supported values: <c>occurredAt</c>, <c>action</c>, <c>entityType</c>. Defaults to <c>occurredAt</c>.</summary>
    public string? SortBy { get; set; } = "occurredAt";

    /// <summary>When true, results are returned in descending order. Defaults to newest first.</summary>
    public bool Descending { get; set; } = true;
}
