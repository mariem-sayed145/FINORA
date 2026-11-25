namespace ERP.Application.DTOs.Billing;

/// <summary>
/// Result of recording or reversing a payment (E130 and E134).
/// </summary>
/// <remarks>
/// The response carries both the payment and the invoice figures it changed so
/// the client can update the screen without a second round trip.
/// </remarks>
public sealed class PaymentResultDto
{
    /// <summary>The payment that was created or reversed.</summary>
    public PaymentDto Payment { get; init; } = new();

    /// <summary>Invoice figures after the operation.</summary>
    public InvoiceSummaryAfterPaymentDto Invoice { get; init; } = new();
}

/// <summary>
/// Post-payment snapshot of the affected invoice.
/// </summary>
public sealed class InvoiceSummaryAfterPaymentDto
{
    /// <summary>Subtotal + Tax − Discount.</summary>
    public decimal Total { get; init; }

    /// <summary>Sum of payments that have not been reversed.</summary>
    public decimal TotalPaid { get; init; }

    /// <summary>Total − TotalPaid.</summary>
    public decimal RemainingBalance { get; init; }

    /// <summary>Status derived from the payment totals and the due date.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>Opaque optimistic-concurrency token of the invoice.</summary>
    public string Version { get; init; } = string.Empty;
}
