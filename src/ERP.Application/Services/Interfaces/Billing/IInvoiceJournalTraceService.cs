using ERP.Application.Common.Results;
using ERP.Application.DTOs.Accounting;

namespace ERP.Application.Services.Interfaces.Billing;

/// <summary>
/// Read-only trace from an invoice to the accounting entries it produced
/// (SRS-FR-059, SRS-INT-005, BRU-06; endpoint E129).
/// </summary>
public interface IInvoiceJournalTraceService
{
    /// <summary>
    /// Returns the journal entries whose source is this invoice or any of its
    /// payments.
    /// </summary>
    /// <param name="invoiceId">The invoice being traced.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<GenericResult<IReadOnlyList<JournalEntrySummaryDto>>> GetForInvoiceAsync(
        Guid invoiceId,
        CancellationToken cancellationToken = default);
}
