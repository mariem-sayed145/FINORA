using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Expenses;

/// <summary>
/// Request body for creating an expense category (endpoint E136).
/// </summary>
public sealed class CreateExpenseCategoryDto
{
    /// <summary>Short unique code (stored upper-case). Maximum 50 characters.</summary>
    [Required]
    [MaxLength(50)]
    public string Code { get; init; } = string.Empty;

    /// <summary>Display name; must be unique ignoring case. Maximum 200 characters.</summary>
    [Required]
    [MaxLength(200)]
    public string Name { get; init; } = string.Empty;

    /// <summary>Optional description. Maximum 1000 characters.</summary>
    [MaxLength(1000)]
    public string? Description { get; init; }
}
