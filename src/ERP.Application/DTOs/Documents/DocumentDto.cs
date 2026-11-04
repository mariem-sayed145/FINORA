namespace ERP.Application.DTOs.Documents;

public sealed class DocumentDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? ContentType { get; set; }
    public long SizeBytes { get; set; }
    public Guid UploadedBy { get; set; }
    public DateTime UploadedAt { get; set; }
    public string? Description { get; set; }
    public bool IsDeleted { get; set; }

    public List<DocumentAssociationDto> Associations { get; set; } = [];
}

public sealed class DocumentAssociationDto
{
    public Guid AssociationId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
}