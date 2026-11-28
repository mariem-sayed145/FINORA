using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Billing;

/// <summary>
/// Request body for previewing invoice totals (endpoint E120).
/// </summary>
/// <remarks>
/// Nothing is persisted by this operation. The same calculation rules used by
/// invoice creation apply here so the client can show a live preview.
/// </remarks>
public sealed class CalculateInvoiceTotalsDto
{
    /// <summary>Invoice-level tax amount.</summary>
    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal TaxAmount { get; init; }

    /// <summary>Invoice-level discount amount; must not exceed subtotal + tax.</summary>
    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal DiscountAmount { get; init; }

    /// <summary>Lines to total; at least one is required.</summary>
    [Required]
    [MinLength(1)]
    public IReadOnlyList<CalculateInvoiceLineDto> Lines { get; init; } =
        Array.Empty<CalculateInvoiceLineDto>();
}

/// <summary>
/// Minimal line shape accepted by the totals preview (quantity and unit price only).
/// </summary>
public sealed class CalculateInvoiceLineDto
{
    /// <summary>Billed quantity; must be greater than zero.</summary>
    [Range(typeof(decimal), "0.0001", "79228162514264337593543950335")]
    public decimal Quantity { get; init; }

    /// <summary>Price per unit; must not be negative.</summary>
    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal UnitPrice { get; init; }
}
