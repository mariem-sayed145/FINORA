using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Accounting;

/// <summary>Body of add line (E161) and update line (E162). Version is the version of the entry the line belongs to.</summary>
public sealed class SaveJournalLineDto
{
    [Required]
    public Guid AccountId { get; init; }

    public decimal Debit { get; init; }
    public decimal Credit { get; init; }

    [MaxLength(500)]
    public string? Description { get; init; }

    [Required]
    public string Version { get; init; } = string.Empty;
}
