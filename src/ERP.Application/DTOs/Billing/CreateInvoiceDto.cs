using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Billing;

/// <summary>
/// Request body for creating a draft invoice (endpoint E117).
/// </summary>
/// <remarks>
/// The request never carries computed values: subtotal, total and status are
/// derived by the backend and any client-supplied total is rejected
/// (SRS-INV-003, SRS-INT-002).
/// </remarks>
public sealed class CreateInvoiceDto
{
    /// <summary>Client being billed; must exist and be active.</summary>
    [Required]
    public Guid ClientId { get; init; }

    /// <summary>Optional originating contract.</summary>
    public Guid? ContractId { get; init; }

    /// <summary>Optional contracted service this invoice bills for.</summary>
    public Guid? ContractedServiceId { get; init; }

    /// <summary>Optional assignment whose work is being billed.</summary>
    public Guid? AssignmentId { get; init; }

    /// <summary>Payment due date.</summary>
    public DateOnly DueDate { get; init; }

    /// <summary>Invoice-level tax amount; defaults to zero.</summary>
    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal TaxAmount { get; init; }

    /// <summary>Invoice-level discount amount; must not exceed subtotal + tax.</summary>
    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal DiscountAmount { get; init; }

    /// <summary>Optional ISO currency code. Maximum 3 characters.</summary>
    [MaxLength(3)]
    public string? CurrencyCode { get; init; }

    /// <summary>Optional free-text notes. Maximum 2000 characters.</summary>
    [MaxLength(2000)]
    public string? Notes { get; init; }

    /// <summary>Billed lines; at least one is required.</summary>
    [Required]
    [MinLength(1)]
    public IReadOnlyList<CreateInvoiceLineDto> Lines { get; init; } =
        Array.Empty<CreateInvoiceLineDto>();
}
