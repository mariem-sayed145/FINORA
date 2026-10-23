using ERP.Domain.Common;

namespace ERP.Domain.Entities.Documents;

public class DocumentLink : Entity
{
    public Guid DocumentId { get; set; }
    public Document Document { get; set; } = null!;

    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }

    public DateTime CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
}