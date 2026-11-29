using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Billing;

/// <summary>
/// Request body for crediting an issued invoice (endpoint E127).
/// </summary>
/// <remarks>
/// A credit never edits the invoice itself: it creates a separate compensating
/// record that reduces what the client owes (SRS-FR-041, BRP-07).
/// </remarks>
public sealed class CreditInvoiceDto
{
    /// <summary>Mandatory reason the credit is being issued.</summary>
    [Required]
    [MaxLength(2000)]
    public string Reason { get; init; } = string.Empty;

    /// <summary>Amount to credit; must be greater than zero and no more than the remaining balance.</summary>
    [Range(typeof(decimal), "0.0001", "79228162514264337593543950335")]
    public decimal Amount { get; init; }

    /// <summary>Date the credit takes effect; defaults to today when omitted.</summary>
    public DateOnly? CreditDate { get; init; }

    /// <summary>Optional ISO currency code. Maximum 3 characters.</summary>
    [MaxLength(3)]
    public string? CurrencyCode { get; init; }

    /// <summary>Optimistic-concurrency token from the last read.</summary>
    [Required]
    public string Version { get; init; } = string.Empty;
}
