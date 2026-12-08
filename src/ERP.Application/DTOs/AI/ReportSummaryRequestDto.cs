using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace ERP.Application.DTOs.AI;

/// <summary>Requests a summary of either an owned completed report job or a readable report.</summary>
public sealed class ReportSummaryRequestDto : IValidatableObject
{
    /// <summary>Supported report type when requesting a new report for summarization.</summary>
    [StringLength(40)]
    public string? ReportType { get; init; }

    /// <summary>Object-valued query parameters for the selected report type.</summary>
    public JsonElement? Parameters { get; init; }

    /// <summary>Identifier of an owned completed report-generation job to summarize.</summary>
    public Guid? ReportJobId { get; init; }

    /// <summary>Validates that exactly one supported input form is supplied.</summary>
    /// <param name="validationContext">Validation context provided by the request pipeline.</param>
    /// <returns>Validation errors, if any.</returns>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var hasJob = ReportJobId.HasValue;
        var hasRequest = !string.IsNullOrWhiteSpace(ReportType) && Parameters is { ValueKind: JsonValueKind.Object };
        if (hasJob == hasRequest)
            yield return new ValidationResult(
                "Provide either reportJobId or both reportType and object parameters.",
                [nameof(ReportJobId), nameof(ReportType), nameof(Parameters)]);
    }
}
