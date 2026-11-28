namespace ERP.Application.DTOs.BackgroundProcessing;

/// <summary>
/// Result payload of a finished background job (endpoint E193).
/// </summary>
/// <remarks>
/// The API specification states the concrete result shape depends on the job
/// type. The entity stores the payload as text, so it is returned verbatim here;
/// typed result DTOs can be added per job type once those producers exist.
/// </remarks>
public sealed class JobResultDto
{
    /// <summary>Identifier of the job whose result this is.</summary>
    public Guid JobId { get; init; }

    /// <summary>Type of the job that produced the result.</summary>
    public string Type { get; init; } = string.Empty;

    /// <summary>The stored result payload, as produced by the job.</summary>
    public string? Result { get; init; }

    /// <summary>UTC timestamp at which the job completed.</summary>
    public DateTime? CompletedAt { get; init; }
}
