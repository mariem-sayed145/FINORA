namespace ERP.Application.DTOs.Billing;

/// <summary>
/// Read model for a payment recorded against an invoice (E131–E133).
/// </summary>
public sealed class PaymentDto
{
    /// <summary>Unique identifier of the payment.</summary>
    public Guid Id { get; init; }

    /// <summary>The invoice this payment settles.</summary>
    public Guid InvoiceId { get; init; }

    /// <summary>Amount received; always greater than zero.</summary>
    public decimal Amount { get; init; }

    /// <summary>Date the money was received.</summary>
    public DateTime PaymentDate { get; init; }

    /// <summary>How the money was paid (cash, bank transfer, card...).</summary>
    public string Method { get; init; } = string.Empty;

    /// <summary>Bank or external reference supplied by Finance.</summary>
    public string? Reference { get; init; }

    /// <summary>Pending, Completed, Failed or Reversed.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>Identifier of the payment this record reverses, when it is a reversal.</summary>
    public Guid? ReversalOfPaymentId { get; init; }

    /// <summary>UTC timestamp at which the payment was recorded.</summary>
    public DateTime RecordedAt { get; init; }

    /// <summary>Opaque optimistic-concurrency token echoed back on updates.</summary>
    public string Version { get; init; } = string.Empty;
}
