using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.CRM;

public sealed class CreateCrmActivityDto
{
    [Required]
    [RegularExpression("^(?i:Lead|Opportunity|Client)$")]
    public string EntityType { get; init; } = string.Empty;

    [Required]
    public Guid EntityId { get; init; }

    [Required]
    [MaxLength(2000)]
    public string Text { get; init; } = string.Empty;
}
