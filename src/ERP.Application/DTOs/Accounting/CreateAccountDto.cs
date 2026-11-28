using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Accounting;

public sealed class CreateAccountDto
{
    [Required]
    [MaxLength(30)]
    public string Code { get; init; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Name { get; init; } = string.Empty;

    /// <summary>Asset, Liability, Equity, Revenue or Expense.</summary>
    [Required]
    public string Type { get; init; } = string.Empty;

    public Guid? ParentId { get; init; }

    [MaxLength(1000)]
    public string? Description { get; init; }
}
