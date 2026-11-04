namespace ERP.Application.DTOs.CRM;

public sealed class CrmActivityDto
{
    public Guid Id { get; init; }
    public string EntityType { get; init; } = string.Empty;
    public Guid EntityId { get; init; }
    public string Text { get; init; } = string.Empty;
    public Guid? CreatedBy { get; init; }
    public DateTime CreatedAt { get; init; }
}
