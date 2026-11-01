using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.CRM;

public sealed class LeadNoteDto
{
    [MaxLength(2000)]
    public string? Note { get; init; }

    [Required]
    public string Version { get; init; } = string.Empty;
}
