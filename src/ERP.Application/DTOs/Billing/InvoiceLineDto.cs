namespace ERP.Application.DTOs.Billing;

/// <summary>
/// Read model for a single billed line inside an invoice.
/// </summary>
/// <remarks>
/// The line amount is always quantity × unit price, computed by the backend
/// (SRS-INV-002).
/// </remarks>
public sealed class InvoiceLineDto
{
    /// <summary>Unique identifier of the line.</summary>
    public Guid Id { get; init; }

    /// <summary>What is being billed.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>Billed quantity; always greater than zero.</summary>
    public decimal Quantity { get; init; }

    /// <summary>Price per unit.</summary>
    public decimal UnitPrice { get; init; }

    /// <summary>Quantity × UnitPrice.</summary>
    public decimal LineAmount { get; init; }

    /// <summary>Optional link to the catalog service being billed.</summary>
    public Guid? ServiceId { get; init; }

    /// <summary>Optional link to the timesheet justifying billable time.</summary>
    public Guid? TimesheetId { get; init; }

    /// <summary>Optional link to the task whose work is being billed.</summary>
    public Guid? TaskId { get; init; }
}
