using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.AI;

/// <summary>Request for an advisory analysis of a trusted profit-and-loss report.</summary>
public sealed class FinancialAnalysisRequestDto
{
    /// <summary>Analysis category supplied for the model context.</summary>
    [Required, StringLength(100, MinimumLength = 2)]
    public string AnalysisType { get; init; } = string.Empty;

    /// <summary>Optional user question; treated as untrusted prompt content.</summary>
    [StringLength(2000)]
    public string? Question { get; init; }

    /// <summary>Inclusive reporting period used to calculate trusted financial figures.</summary>
    [Required]
    public AiPeriodDto Period { get; init; } = new();
}
