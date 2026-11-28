using ERP.Domain.Common;

namespace ERP.Domain.Entities.AI;

/// <summary>
/// The stored output of one AI request (facts block + commentary as JSON). It is advisory text, not a source of
/// financial truth, and it expires (retention is still TBD, SRS-AI-010).
/// </summary>
public class AIResult : Entity
{
    public Guid AIRequestId { get; set; }
    public string ResultJson { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
