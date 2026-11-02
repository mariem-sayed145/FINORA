using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.CRM;

public sealed class CreateClientDto
{
    [Required]
    [MaxLength(200)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(50)]
    public string? Identifier { get; init; }

    [EmailAddress]
    [MaxLength(256)]
    public string? Email { get; init; }

    [MaxLength(30)]
    public string? Phone { get; init; }

    [MaxLength(1000)]
    public string? Address { get; init; }

    [MaxLength(100)]
    public string? Industry { get; init; }

    public Guid? OriginOpportunityId { get; init; }
}
