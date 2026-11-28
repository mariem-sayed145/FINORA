using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Billing;

/// <summary>
/// Request body for updating a draft invoice header (endpoint E119).
/// </summary>
/// <remarks>
/// Only drafts may be updated; issued invoices are corrected through
/// cancellation or credit (BRP-07). Totals are recomputed by the backend.
/// </remarks>
public sealed class UpdateInvoiceDto
{
    /// <summary>Payment due date.</summary>
    public DateOnly DueDate { get; init; }

    /// <summary>Invoice-level tax amount.</summary>
    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal TaxAmount { get; init; }

    /// <summary>Invoice-level discount amount; must not exceed subtotal + tax.</summary>
    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal DiscountAmount { get; init; }

    /// <summary>Optional originating contract.</summary>
    public Guid? ContractId { get; init; }

    /// <summary>Optional contracted service this invoice bills for.</summary>
    public Guid? ContractedServiceId { get; init; }

    /// <summary>Optional assignment whose work is being billed.</summary>
    public Guid? AssignmentId { get; init; }

    /// <summary>Optional ISO currency code. Maximum 3 characters.</summary>
    [MaxLength(3)]
    public string? CurrencyCode { get; init; }

    /// <summary>Optional free-text notes. Maximum 2000 characters.</summary>
    [MaxLength(2000)]
    public string? Notes { get; init; }

    /// <summary>Optimistic-concurrency token from the last read.</summary>
    [Required]
    public string Version { get; init; } = string.Empty;
}
