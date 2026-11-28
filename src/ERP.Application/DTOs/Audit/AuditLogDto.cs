namespace ERP.Application.DTOs.Audit;

/// <summary>
/// Read model representing a single audit trail record.
/// </summary>
/// <remarks>
/// Implements the FINORA API contract for E189 (<c>GET /api/v1/audit-logs</c>) and
/// E190 (<c>GET /api/v1/audit-logs/{id}</c>). See SRS-AUD-001 and SRS-AUD-003:
/// an audit record must answer who, what, when, which entity, what changed and,
/// where applicable, which financial transaction was affected.
/// </remarks>
public sealed class AuditLogDto
{
    /// <summary>Unique identifier of the audit record.</summary>
    public Guid Id { get; set; }

    /// <summary>Identifier of the user (actor) who performed the audited operation. Null for system actions.</summary>
    public Guid? ActorId { get; set; }

    /// <summary>Name of the action that was audited (for example <c>Create</c>, <c>Update</c>, <c>Post</c>).</summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>Type of the entity that was affected (for example <c>Invoice</c>, <c>Payment</c>).</summary>
    public string EntityType { get; set; } = string.Empty;

    /// <summary>Identifier of the affected entity as text; may be null when the operation is not tied to one record.</summary>
    public string? EntityId { get; set; }

    /// <summary>Serialized snapshot of the values before the change. Not included in list responses.</summary>
    public string? OldValues { get; set; }

    /// <summary>Serialized snapshot of the values after the change. Not included in list responses.</summary>
    public string? NewValues { get; set; }

    /// <summary>UTC timestamp at which the audited operation occurred.</summary>
    public DateTime OccurredAt { get; set; }

    /// <summary>Correlation identifier propagated across request, event, job and audit (SRS-NFR-011).</summary>
    public string? CorrelationId { get; set; }
}
