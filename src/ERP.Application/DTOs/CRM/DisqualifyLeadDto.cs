using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.CRM;

public sealed class DisqualifyLeadDto
{
    [Required]
    [MaxLength(2000)]
    public string Reason { get; init; } = string.Empty;

    [Required]
    public string Version { get; init; } = string.Empty;
}
