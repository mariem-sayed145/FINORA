using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Accounting;

public sealed class PostJournalEntryDto
{
    /// <summary>The entry's current version, from the last time it was read.</summary>
    [Required]
    public string Version { get; init; } = string.Empty;
}
