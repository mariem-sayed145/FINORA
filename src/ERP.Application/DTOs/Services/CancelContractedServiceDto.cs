using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Services;

public sealed class CancelContractedServiceDto
{
    [Required]
    public string Version { get; init; } = string.Empty;

    [Required]
    [MaxLength(1000)]
    public string Reason { get; init; } = string.Empty;
}
