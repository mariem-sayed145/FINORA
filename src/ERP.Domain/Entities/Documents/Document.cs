using ERP.Domain.Common;

namespace ERP.Domain.Entities.Documents;

public class Document : AuditableEntity , ISoftDeletable
{
    public string FileName { get; set; } = string.Empty;
    public string? ContentType { get; set; }
    public long FileSizeBytes { get; set; }
    public string StorageKey { get; set; } = string.Empty;
    public string? Description { get; set; }

    public string Category { get; set; } = string.Empty;

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
    
    public ICollection<DocumentLink> Links { get; set; } = new List<DocumentLink>();
}