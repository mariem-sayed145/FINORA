using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.AI;

/// <summary>Filters an advisory anomaly review to a period and optional expense dimensions.</summary>
public sealed class AnomalyDetectionRequestDto
{
    /// <summary>First expense date included in the review.</summary>
    [Required]
    public DateOnly From { get; init; }

    /// <summary>Last expense date included in the review.</summary>
    [Required]
    public DateOnly To { get; init; }

    /// <summary>Optional expense category filter.</summary>
    public Guid? CategoryId { get; init; }

    /// <summary>Optional contract filter.</summary>
    public Guid? ContractId { get; init; }
}
