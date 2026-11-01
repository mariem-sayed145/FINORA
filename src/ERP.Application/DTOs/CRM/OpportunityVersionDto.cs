using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.CRM;

public sealed class OpportunityVersionDto
{
    [Required]
    public string Version { get; init; } = string.Empty;
}