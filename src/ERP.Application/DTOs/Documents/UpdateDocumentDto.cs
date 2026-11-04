namespace ERP.Application.DTOs.Documents;

public sealed class UpdateDocumentDto
{
    public string? Name { get; set; }
    public string? Category { get; set; }
    public string? Description { get; set; }
}

public sealed class CreateDocumentAssociationDto
{
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
}