using ERP.Domain.Common;

namespace ERP.Domain.Entities.BackgroundProcessing;

public class BackgroundJob : Entity
{
    /// <summary>
    /// Identifier of the user who submitted the job. Jobs are visible to their
    /// requester only (SRS-BG-002, API §28 scope: self).
    /// </summary>
    public Guid? RequestedByUserId { get; set; }

    /// <summary>Optional correlation identifier propagated from the submitting request.</summary>
    public string? CorrelationId { get; set; }

    public string JobType { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public string? Payload { get; set; }
    public int RetryCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? NextAttemptAt { get; set; }
    public string? ErrorMessage { get; set; }
}