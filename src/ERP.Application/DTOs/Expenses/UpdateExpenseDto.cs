using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Expenses;

/// <summary>
/// Request body for updating an expense (endpoint E143).
/// </summary>
/// <remarks>
/// Status changes use the dedicated approve/reject actions, so this DTO exposes
/// no status field. Rejected expenses are read-only and cannot be updated.
/// </remarks>
public sealed class UpdateExpenseDto
{
    /// <summary>Recorded amount; must be greater than zero.</summary>
    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; init; }

    /// <summary>Date the expense was incurred; must not be in the future.</summary>
    public DateOnly ExpenseDate { get; init; }

    /// <summary>Category the expense is classified under; must exist and be active.</summary>
    [Required]
    public Guid CategoryId { get; init; }

    /// <summary>What the expense was for. Maximum 500 characters.</summary>
    [Required]
    [MaxLength(500)]
    public string Description { get; init; } = string.Empty;

    /// <summary>Optional reference number. When omitted the service generates one.</summary>
    [MaxLength(50)]
    public string? ReferenceNumber { get; init; }

    /// <summary>Optional ISO currency code. Maximum 3 characters.</summary>
    [MaxLength(3)]
    public string? CurrencyCode { get; init; }

    /// <summary>Optional employee link for the expense.</summary>
    public Guid? EmployeeId { get; init; }

    /// <summary>Optional contract link for the expense.</summary>
    public Guid? ContractId { get; init; }

    /// <summary>Optional assignment link for the expense.</summary>
    public Guid? AssignmentId { get; init; }

    /// <summary>Optimistic-concurrency token from the last read.</summary>
    [Required]
    public string Version { get; init; } = string.Empty;
}
