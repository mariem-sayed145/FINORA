using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Accounting;

/// <summary>Body of activate (E150) and deactivate (E151).</summary>
public sealed class AccountStateChangeDto
{
    [Required]
    public string Version { get; init; } = string.Empty;
}
