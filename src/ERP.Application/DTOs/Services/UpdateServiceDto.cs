using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Services;

public sealed class UpdateServiceDto
{
    [Required]
    [MaxLength(50)]
    public string Code { get; init; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(100)]
    public string? Category { get; init; }

    [MaxLength(2000)]
    public string? Description { get; init; }

    [Required]
    public string Version { get; init; } = string.Empty;
}
