using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Accounting;

/// <summary>A line sent when creating or replacing the lines of a draft entry. Exactly one of Debit and Credit must be above zero.</summary>
public sealed class JournalLineInputDto
{
    [Required]
    public Guid AccountId { get; init; }

    public decimal Debit { get; init; }
    public decimal Credit { get; init; }

    [MaxLength(500)]
    public string? Description { get; init; }
}
