using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.CRM;

public sealed class UpdateLeadDto : IValidatableObject
{
    [Required]
    [MaxLength(100)]
    public string FirstName { get; init; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; init; } = string.Empty;

    [MaxLength(200)]
    public string? CompanyName { get; init; }

    [EmailAddress]
    [MaxLength(256)]
    public string? Email { get; init; }

    [MaxLength(30)]
    public string? PhoneNumber { get; init; }

    [MaxLength(100)]
    public string? Source { get; init; }

    [MaxLength(2000)]
    public string? Notes { get; init; }

    [Required]
    public string Version { get; init; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Email) &&
            string.IsNullOrWhiteSpace(PhoneNumber))
        {
            yield return new ValidationResult("At least an email address or phone number is required.",
                [nameof(Email), nameof(PhoneNumber) ]);
        }
    }
}