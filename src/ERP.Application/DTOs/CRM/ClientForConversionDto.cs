using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.CRM;

public sealed class ClientForConversionDto
{
    [Required]
    [MaxLength(200)]
    public string Name { get; init; } = string.Empty;

    [EmailAddress]
    [MaxLength(256)]
    public string? Email { get; init; }

    [MaxLength(30)]
    public string? Phone { get; init; }

    [MaxLength(50)]
    public string? Identifier { get; init; }
}
