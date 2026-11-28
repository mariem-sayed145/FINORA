using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ERP.Application.DTOs.Accounting;

public sealed class UpdateJournalEntryDto
{
    [Required]
    public DateOnly? EntryDate { get; init; }

    [MaxLength(100)]
    public string? Reference { get; init; }

    [MaxLength(1000)]
    public string? Description { get; init; }

    /// <summary>Optional. When sent, it replaces all the lines of the entry.</summary>
    public List<JournalLineInputDto>? Lines { get; init; }

    [Required]
    public string Version { get; init; } = string.Empty;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtraProperties { get; set; }
}
