using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Billing;

/// <summary>
/// Request body for reversing a recorded payment (endpoint E134).
/// </summary>
/// <remarks>
/// The original payment is never deleted: a compensating record is created that
/// points back at it through <c>reversalOfPaymentId</c> (SRS-PAY-003).
/// </remarks>
public sealed class ReversePaymentDto
{
    /// <summary>Mandatory reason the payment is being reversed.</summary>
    [Required]
    [MaxLength(2000)]
    public string Reason { get; init; } = string.Empty;

    /// <summary>Date the reversal takes effect; defaults to today when omitted.</summary>
    public DateOnly? ReversalDate { get; init; }

    /// <summary>Optimistic-concurrency token of the payment from the last read.</summary>
    [Required]
    public string Version { get; init; } = string.Empty;
}
