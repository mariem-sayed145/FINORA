using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Billing;

/// <summary>
/// Request body for recording a payment against an invoice (endpoint E130).
/// </summary>
/// <remarks>
/// The client supplies only what it actually knows: amount, date, method and an
/// optional bank reference. Status and identifiers are assigned by the backend.
/// </remarks>
public sealed class CreatePaymentDto
{
    /// <summary>Amount received; must be greater than zero and must not exceed the remaining balance.</summary>
    [Range(typeof(decimal), "0.0001", "79228162514264337593543950335")]
    public decimal Amount { get; init; }

    /// <summary>Date the money was received; must not be in the future.</summary>
    public DateOnly PaymentDate { get; init; }

    /// <summary>How the money was paid (for example Cash, BankTransfer, Card).</summary>
    [Required]
    [MaxLength(50)]
    public string Method { get; init; } = string.Empty;

    /// <summary>Optional bank or external reference. Maximum 150 characters.</summary>
    [MaxLength(150)]
    public string? Reference { get; init; }

    /// <summary>Optional ISO currency code. Maximum 3 characters.</summary>
    [MaxLength(3)]
    public string? CurrencyCode { get; init; }

    /// <summary>Optional free-text notes. Maximum 2000 characters.</summary>
    [MaxLength(2000)]
    public string? Notes { get; init; }
}
