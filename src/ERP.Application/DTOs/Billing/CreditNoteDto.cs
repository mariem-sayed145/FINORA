namespace ERP.Application.DTOs.Billing;

/// <summary>
/// Read model for a credit issued against an invoice.
/// </summary>
public sealed class CreditNoteDto
{
    /// <summary>Unique identifier of the credit note.</summary>
    public Guid Id { get; init; }

    /// <summary>Human-readable reference shown to Finance.</summary>
    public string Reference { get; init; } = string.Empty;

    /// <summary>The invoice this credit reduces.</summary>
    public Guid InvoiceId { get; init; }

    /// <summary>Amount credited.</summary>
    public decimal Amount { get; init; }

    /// <summary>Why the credit was issued.</summary>
    public string Reason { get; init; } = string.Empty;

    /// <summary>Date the credit takes effect.</summary>
    public DateOnly CreditDate { get; init; }

    /// <summary>UTC creation timestamp.</summary>
    public DateTime CreatedAt { get; init; }
}
