using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Billing;

/// <summary>
/// Request body describing one billed line, used when creating an invoice
/// (E117) or adding a line to a draft invoice (E122).
/// </summary>
public sealed class CreateInvoiceLineDto
{
    /// <summary>What is being billed. Maximum 500 characters.</summary>
    [Required]
    [MaxLength(500)]
    public string Description { get; init; } = string.Empty;

    /// <summary>Billed quantity; must be greater than zero.</summary>
    [Range(typeof(decimal), "0.0001", "79228162514264337593543950335")]
    public decimal Quantity { get; init; }

    /// <summary>Price per unit; must not be negative.</summary>
    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal UnitPrice { get; init; }

    /// <summary>Optional link to the catalog service being billed.</summary>
    public Guid? ServiceId { get; init; }

    /// <summary>Optional link to a timesheet justifying billable time.</summary>
    public Guid? TimesheetId { get; init; }

    /// <summary>Optional link to the task whose work is being billed.</summary>
    public Guid? TaskId { get; init; }
}
