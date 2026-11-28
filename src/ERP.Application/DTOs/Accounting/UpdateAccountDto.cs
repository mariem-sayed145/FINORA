using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Accounting;

/// <summary>
/// Replaces name, parent and description. Code and Type are optional: leave them out (or send the current
/// values) to keep them. Changing either is refused once the account has posted lines (spec E149).
/// </summary>
public sealed class UpdateAccountDto
{
    [Required]
    [MaxLength(200)]
    public string Name { get; init; } = string.Empty;

    /// <summary>The parent account. Null makes the account a top-level account.</summary>
    public Guid? ParentId { get; init; }

    [MaxLength(1000)]
    public string? Description { get; init; }

    [MaxLength(30)]
    public string? Code { get; init; }

    public string? Type { get; init; }

    [Required]
    public string Version { get; init; } = string.Empty;
}
