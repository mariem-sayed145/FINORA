using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.CRM;

public sealed class TransitionsLeadDto
{
    [MaxLength(2000)]
    public string? Note { get; init; }
}