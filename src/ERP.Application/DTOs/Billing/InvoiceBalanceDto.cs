namespace ERP.Application.DTOs.Billing;

/// <summary>
/// Status and remaining balance of an invoice (endpoint E128).
/// </summary>
/// <remarks>
/// RemainingBalance = Total − Σ valid payments and is never editable
/// (BRU-03, SRS-INV-008).
/// </remarks>
public sealed class InvoiceBalanceDto
{
    /// <summary>The invoice these figures belong to.</summary>
    public Guid InvoiceId { get; init; }

    /// <summary>Subtotal + Tax − Discount.</summary>
    public decimal Total { get; init; }

    /// <summary>Sum of payments that have not been reversed.</summary>
    public decimal TotalPaid { get; init; }

    /// <summary>Total − TotalPaid.</summary>
    public decimal RemainingBalance { get; init; }

    /// <summary>Current lifecycle state of the invoice.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>Payment due date.</summary>
    public DateOnly DueDate { get; init; }

    /// <summary>Number of days past the due date with a remaining balance; zero when not overdue.</summary>
    public int DaysOverdue { get; init; }

    /// <summary>Opaque optimistic-concurrency token.</summary>
    public string Version { get; init; } = string.Empty;
}
