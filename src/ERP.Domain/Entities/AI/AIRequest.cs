using ERP.Domain.Common;
using ERP.Domain.Enums;

namespace ERP.Domain.Entities.AI;

public class AIRequest : Entity
{
    public Guid RequestedBy { get; set; }

    public string RequestType { get; set; } = string.Empty;
    public AIRequestStatus Status { get; set; } = AIRequestStatus.Pending;
    public string? InputSummary { get; set; }
    public string? Provider { get; set; }
    public string? Model { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? ErrorMessage { get; set; }
}