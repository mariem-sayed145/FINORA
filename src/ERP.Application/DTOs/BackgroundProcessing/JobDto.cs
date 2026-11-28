namespace ERP.Application.DTOs.BackgroundProcessing;

/// <summary>
/// Read model for a background job (API §28, endpoints E191–E194).
/// </summary>
/// <remarks>
/// The API exposes the SRS lifecycle names (Queued, Running, Succeeded, Failed,
/// Cancelled). Storage uses the entity's own values and is translated at the
/// boundary by <c>BackgroundJobServices</c>, so no schema change is needed.
/// </remarks>
public sealed class JobDto
{
    /// <summary>Unique identifier of the job.</summary>
    public Guid Id { get; init; }

    /// <summary>Type of work being performed (for example ReportGeneration).</summary>
    public string Type { get; init; } = string.Empty;

    /// <summary>Queued, Running, Succeeded, Failed or Cancelled.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>Identifier of the user who submitted the job.</summary>
    public Guid? RequestedBy { get; init; }

    /// <summary>Short summary of the parameters the job was created with.</summary>
    public string? ParametersSummary { get; init; }

    /// <summary>UTC creation timestamp.</summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>UTC timestamp at which execution started, when it has.</summary>
    public DateTime? StartedAt { get; init; }

    /// <summary>UTC timestamp at which the job finished, when it has.</summary>
    public DateTime? CompletedAt { get; init; }

    /// <summary>True once a retrievable result exists for this job.</summary>
    public bool ResultAvailable { get; init; }

    /// <summary>Failure reason when the job did not succeed.</summary>
    public string? ErrorSummary { get; init; }

    /// <summary>Correlation identifier propagated from the submitting request.</summary>
    public string? CorrelationId { get; init; }
}
