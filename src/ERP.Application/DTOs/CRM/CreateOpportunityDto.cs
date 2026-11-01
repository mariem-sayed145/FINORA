using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.CRM;

public sealed class CreateOpportunityDto : IValidatableObject
{
    public Guid LeadId { get; init; }

    [Required]
    [MaxLength(200)]
    public string Name { get; init; } = string.Empty;

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal? ExpectedValue { get; init; }

    [Required]
    public IReadOnlyList<Guid> ServiceInterestIds { get; init; } = [];

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (LeadId == Guid.Empty)
        {
            yield return new ValidationResult(
                "LeadId is required.",
                [nameof(LeadId)]);
        }

        if (ServiceInterestIds is null || ServiceInterestIds.Count == 0)
        {
            yield return new ValidationResult(
                "At least one service interest is required.",
                [nameof(ServiceInterestIds)]);

            yield break;
        }

        if (ServiceInterestIds.Any(id => id == Guid.Empty))
        {
            yield return new ValidationResult(
                "ServiceInterestIds cannot contain an empty ID.",
                [nameof(ServiceInterestIds)]);
        }

        if (ServiceInterestIds.Distinct().Count() != ServiceInterestIds.Count)
        {
            yield return new ValidationResult(
                "ServiceInterestIds cannot contain duplicates.",
                [nameof(ServiceInterestIds)]);
        }
    }
}