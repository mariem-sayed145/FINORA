namespace ERP.Application.DTOs.Expenses;

/// <summary>
/// Read model for an expense record (API endpoints E140–E145).
/// </summary>
/// <remarks>
/// Implements the SRS-FR-046 contract: an expense carries an amount, a date,
/// a category and optional business context links (contract, assignment,
/// department) plus supporting documents.
/// </remarks>
public sealed class ExpenseDto
{
    /// <summary>Unique identifier of the expense.</summary>
    public Guid Id { get; init; }

    /// <summary>Human-readable reference number shown to Finance.</summary>
    public string ReferenceNumber { get; init; } = string.Empty;

    /// <summary>Description of what the expense was for.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>Recorded amount; must be greater than zero.</summary>
    public decimal Amount { get; init; }

    /// <summary>ISO currency code when recorded, otherwise null.</summary>
    public string? CurrencyCode { get; init; }

    /// <summary>Date the expense was incurred.</summary>
    public DateOnly ExpenseDate { get; init; }

    /// <summary>Lifecycle state: Draft, Submitted, Approved, Rejected or Paid.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>Identifier of the category used to classify this expense.</summary>
    public Guid CategoryId { get; init; }

    /// <summary>Optional link to the employee the expense belongs to.</summary>
    public Guid? EmployeeId { get; init; }

    /// <summary>Optional link to the contract the expense relates to.</summary>
    public Guid? ContractId { get; init; }

    /// <summary>Optional link to the assignment the expense relates to.</summary>
    public Guid? AssignmentId { get; init; }

    /// <summary>UTC creation timestamp.</summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>Opaque optimistic-concurrency token echoed back on updates.</summary>
    public string Version { get; init; } = string.Empty;
}
