using ERP.Domain.Common;

namespace ERP.Domain.Entities.Billing;

/// <summary>
/// A credit issued against an invoice, recording an amount that is no longer owed
/// (SRS-FR-041, BRP-07).
/// </summary>
/// <remarks>
/// Follows the same correction model the team already uses for payments: the
/// original invoice is never edited or deleted — a separate compensating record
/// is created instead, so the financial history stays auditable.
/// </remarks>
public class CreditNote : AuditableEntity
{
    /// <summary>Human-readable reference shown to Finance.</summary>
    public string Reference { get; set; } = string.Empty;

    /// <summary>The invoice this credit reduces.</summary>
    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;

    /// <summary>Amount credited; always greater than zero.</summary>
    public decimal Amount { get; set; }

    /// <summary>Why the credit was issued.</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>Date the credit takes effect.</summary>
    public DateOnly CreditDate { get; set; }

    /// <summary>Optional ISO currency code.</summary>
    public string? CurrencyCode { get; set; }
}
