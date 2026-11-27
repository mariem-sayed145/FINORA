using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Services;

public sealed class ContractVersionDto
{
    [Required]
    public string Version { get; init; } = string.Empty;
}