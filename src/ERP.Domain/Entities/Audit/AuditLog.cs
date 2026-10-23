using ERP.Domain.Common;

namespace ERP.Domain.Entities.Audit;

public class AuditLog : Entity
{
    public Guid? ActorId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public DateTime OccurredAt { get; set; }
    public string? CorrelationId { get; set; }
}