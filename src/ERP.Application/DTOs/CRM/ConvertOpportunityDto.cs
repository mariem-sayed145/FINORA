using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.CRM;

public sealed class ConvertOpportunityDto : IValidatableObject
{
    public Guid? LinkToExistingClientId { get; init; }

    public ClientForConversionDto? Client { get; init; }

    [Required]
    public string Version { get; init; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (LinkToExistingClientId.HasValue == (Client is not null))
        {
            yield return new ValidationResult(
                "Provide either LinkToExistingClientId or Client, but not both.",
                [nameof(LinkToExistingClientId), nameof(Client)]);
        }

        if (LinkToExistingClientId == Guid.Empty)
        {
            yield return new ValidationResult(
                "LinkToExistingClientId cannot be empty.",
                [nameof(LinkToExistingClientId)]);
        }
    }
}
