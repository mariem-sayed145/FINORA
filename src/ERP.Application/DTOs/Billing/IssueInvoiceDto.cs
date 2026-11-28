using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Billing;

/// <summary>
/// Request body for issuing a draft invoice (endpoint E125).
/// </summary>
/// <remarks>
/// The issue date is supplied by the caller because posting rules for back-dated
/// entries are still open in the SRS (SRS-JE-007). The due date must not be
/// earlier than the issue date.
/// </remarks>
public sealed class IssueInvoiceDto
{
    /// <summary>Date the invoice is issued.</summary>
    public DateOnly IssueDate { get; init; }

    /// <summary>Payment due date; must not be earlier than <see cref="IssueDate"/>.</summary>
    public DateOnly DueDate { get; init; }

    /// <summary>Optimistic-concurrency token from the last read.</summary>
    [Required]
    public string Version { get; init; } = string.Empty;
}
