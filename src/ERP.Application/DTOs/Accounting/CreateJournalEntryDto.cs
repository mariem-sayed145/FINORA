using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ERP.Application.DTOs.Accounting;

public sealed class CreateJournalEntryDto
{
    [Required]
    public DateOnly? EntryDate { get; init; }

    [MaxLength(100)]
    public string? Reference { get; init; }

    [MaxLength(1000)]
    public string? Description { get; init; }

    [Required]
    public List<JournalLineInputDto> Lines { get; init; } = [];

    /// <summary>Catches fields the API does not accept, so status, entryNumber and sourceType can be refused with a 400.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtraProperties { get; set; }
}
