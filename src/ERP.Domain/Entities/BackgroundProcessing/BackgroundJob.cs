using ERP.Domain.Common;

namespace ERP.Domain.Entities.BackgroundProcessing;

public class BackgroundJob : Entity
{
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