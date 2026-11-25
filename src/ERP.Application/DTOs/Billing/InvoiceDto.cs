namespace ERP.Application.DTOs.Billing;

/// <summary>
/// Read model for an invoice (API endpoints E116–E128).
/// </summary>
/// <remarks>
/// All monetary values are server-computed and read-only for clients
/// (SRS-INV-003, SRS-INT-002). See BRU-02:
/// Total = Subtotal + Tax − Discount.
/// </remarks>
public sealed class InvoiceDto
{
    /// <summary>Unique identifier of the invoice.</summary>
    public Guid Id { get; init; }

    /// <summary>System-generated invoice number (unique).</summary>
    public string InvoiceNumber { get; init; } = string.Empty;

    /// <summary>Client being billed.</summary>
    public Guid ClientId { get; init; }

    /// <summary>Optional originating contract.</summary>
    public Guid? ContractId { get; init; }

    /// <summary>Optional contracted service this invoice bills for.</summary>
    public Guid? ContractedServiceId { get; init; }

    /// <summary>Optional assignment whose work is being billed.</summary>
    public Guid? AssignmentId { get; init; }

    /// <summary>Date the invoice was issued. Null while the invoice is a draft.</summary>
    public DateOnly? IssueDate { get; init; }

    /// <summary>Payment due date.</summary>
    public DateOnly DueDate { get; init; }

    /// <summary>Sum of all line amounts: Σ(Quantity × UnitPrice).</summary>
    public decimal Subtotal { get; init; }

    /// <summary>Invoice-level tax amount.</summary>
    public decimal TaxAmount { get; init; }

    /// <summary>Invoice-level discount amount.</summary>
    public decimal DiscountAmount { get; init; }

    /// <summary>Subtotal + Tax − Discount.</summary>
    public decimal Total { get; init; }

    /// <summary>Sum of payments that have not been reversed.</summary>
    public decimal TotalPaid { get; init; }

    /// <summary>Total − TotalPaid.</summary>
    public decimal RemainingBalance { get; init; }

    /// <summary>Draft, Issued, PartiallyPaid, Paid, Overdue or Cancelled.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>Billed lines belonging to this invoice.</summary>
    public IReadOnlyList<InvoiceLineDto> Lines { get; init; } = Array.Empty<InvoiceLineDto>();

    /// <summary>UTC creation timestamp.</summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>Opaque optimistic-concurrency token echoed back on updates.</summary>
    public string Version { get; init; } = string.Empty;
}
