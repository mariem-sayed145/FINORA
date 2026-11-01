using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.CRM;

public sealed class LoseOpportunityDto
{
    [Required]
    [MaxLength(1000)]
    public string Reason { get; init; } = string.Empty;

    [Required]
    public string Version { get; init; } = string.Empty;
}