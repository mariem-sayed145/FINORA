using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Services;

public sealed class UpdateContractedServiceDto
{
    [MaxLength(2000)]
    public string? Description { get; init; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal? Price { get; init; }

    [MaxLength(100)]
    public string? BillingBasis { get; init; }

    [Required]
    public string Version { get; init; } = string.Empty;
}
