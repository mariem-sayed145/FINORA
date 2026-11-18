namespace ERP.Application.DTOs.Billing;

/// <summary>
/// Preview of the totals an invoice would have, without persisting anything
/// (endpoint E120).
/// </summary>
public sealed class InvoiceTotalsDto
{
    /// <summary>Σ(Quantity × UnitPrice) across all lines.</summary>
    public decimal Subtotal { get; init; }

    /// <summary>Invoice-level tax amount as supplied in the request.</summary>
    public decimal TaxAmount { get; init; }

    /// <summary>Invoice-level discount amount as supplied in the request.</summary>
    public decimal DiscountAmount { get; init; }

    /// <summary>Subtotal + Tax − Discount (BRU-02).</summary>
    public decimal Total { get; init; }

    /// <summary>Computed amount for each submitted line, in request order.</summary>
    public IReadOnlyList<decimal> LineAmounts { get; init; } = Array.Empty<decimal>();
}
