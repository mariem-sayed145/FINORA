using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Services;

public sealed class ChangeContractStatusDto
{
    [Required]
    public string Version { get; init; } = string.Empty;

    [MaxLength(1000)]
    public string? Reason { get; init; }
}