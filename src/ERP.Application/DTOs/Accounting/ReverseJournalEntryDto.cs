using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Accounting;

public sealed class ReverseJournalEntryDto
{
    /// <summary>Why the entry is reversed. Required.</summary>
    [Required]
    [MaxLength(500)]
    public string Reason { get; init; } = string.Empty;

    /// <summary>The date of the reversing entry. When it is not sent, today (UTC) is used.</summary>
    public DateOnly? ReversalDate { get; init; }

    /// <summary>The original entry's current version.</summary>
    [Required]
    public string Version { get; init; } = string.Empty;
}
