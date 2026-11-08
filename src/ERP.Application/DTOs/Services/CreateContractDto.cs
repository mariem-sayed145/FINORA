using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Services;

public sealed class CreateContractDto
{
    [Required]
    public Guid ClientId { get; init; }

    [Required]
    [MaxLength(200)]
    public string Title { get; init; } = string.Empty;

    public DateOnly StartDate { get; init; }
    public DateOnly? EndDate { get; init; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal? Value { get; init; }

    [MaxLength(4000)]
    public string? Terms { get; init; }

    public IReadOnlyList<CreateContractedServiceDto>? Services { get; init; }
}
