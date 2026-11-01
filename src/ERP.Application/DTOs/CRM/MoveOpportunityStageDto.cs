using System.ComponentModel.DataAnnotations;
using ERP.Domain.Enums;

namespace ERP.Application.DTOs.CRM;

public sealed class MoveOpportunityStageDto : IValidatableObject
{
    [Required]
    public OpportunityStage? Stage { get; init; }

    [Required]
    public string Version { get; init; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (Stage is not OpportunityStage.Proposal and not OpportunityStage.Negotiation)
        {
            yield return new ValidationResult(
                "Stage must be Proposal or Negotiation.",
                [nameof(Stage)]);
        }
    }
}