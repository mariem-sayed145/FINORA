using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Billing;

/// <summary>
/// Request body for cancelling an issued invoice (endpoint E126).
/// </summary>
/// <remarks>
/// Cancellation is traceable: the reason is mandatory and recorded with the
/// change. Draft invoices are not cancelled through this endpoint.
/// </remarks>
public sealed class CancelInvoiceDto
{
    /// <summary>Mandatory reason the invoice is being cancelled.</summary>
    [Required]
    [MaxLength(2000)]
    public string Reason { get; init; } = string.Empty;

    /// <summary>Optimistic-concurrency token from the last read.</summary>
    [Required]
    public string Version { get; init; } = string.Empty;
}
