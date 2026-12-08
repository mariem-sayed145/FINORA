using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.AI;

/// <summary>Inclusive start and end dates for an AI analysis period.</summary>
public sealed class AiPeriodDto
{
    /// <summary>First date included in the requested analysis.</summary>
    [Required]
    public DateOnly From { get; init; }

    /// <summary>Last date included in the requested analysis.</summary>
    [Required]
    public DateOnly To { get; init; }
}
