using ERP.Application.Common;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Accounting;
using ERP.Application.Repositories.Billing;
using ERP.Application.Services.Interfaces.Accounting;
using ERP.Application.Services.Interfaces.Billing;

namespace ERP.Application.Services.Implementations.Billing;

/// <summary>
/// Default implementation of <see cref="IInvoiceJournalTraceService"/>.
/// </summary>
/// <remarks>
/// Reads through the Accounting module's own query service rather than touching
/// its tables directly, so invoice code never depends on accounting internals.
/// Entries are collected in two passes: those sourced from the invoice itself and
/// those sourced from each of its payments (API §19, E129).
/// </remarks>
public sealed class InvoiceJournalTraceService : IInvoiceJournalTraceService
{
    private const int PageSize = GetJournalEntriesQueryDto.MaximumPageSize;

    private readonly IInvoiceRepository _invoices;
    private readonly IJournalEntryServices _journalEntries;

    public InvoiceJournalTraceService(
        IInvoiceRepository invoices,
        IJournalEntryServices journalEntries)
    {
        _invoices = invoices ?? throw new ArgumentNullException(nameof(invoices));
        _journalEntries = journalEntries ??
            throw new ArgumentNullException(nameof(journalEntries));
    }

    /// <inheritdoc />
    public async Task<GenericResult<IReadOnlyList<JournalEntrySummaryDto>>> GetForInvoiceAsync(
        Guid invoiceId,
        CancellationToken cancellationToken = default)
    {
        var invoice = await _invoices.GetWithDetailsAsync(invoiceId, cancellationToken);

        if (invoice is null)
            return GenericResult<IReadOnlyList<JournalEntrySummaryDto>>.Failure(
                InvoiceErrors.NotFound);

        var results = new List<JournalEntrySummaryDto>();

        await CollectAsync(JournalSourceTypes.Invoice, invoice.Id, results, cancellationToken);

        foreach (var payment in invoice.Payments)
        {
            await CollectAsync(
                JournalSourceTypes.Payment, payment.Id, results, cancellationToken);
        }

        return GenericResult<IReadOnlyList<JournalEntrySummaryDto>>.Success(results);
    }

    /// <summary>
    /// Adds every entry of one source to <paramref name="results"/>, walking all
    /// pages so a long ledger history is not truncated at the first page.
    /// </summary>
    private async Task CollectAsync(
        string sourceType,
        Guid sourceId,
        List<JournalEntrySummaryDto> results,
        CancellationToken cancellationToken)
    {
        var page = 1;

        while (true)
        {
            var response = await _journalEntries.GetAllAsync(
                new GetJournalEntriesQueryDto
                {
                    SourceType = sourceType,
                    SourceId = sourceId,
                    Page = page,
                    PageSize = PageSize
                },
                cancellationToken);

            if (!response.IsSuccess || response.Data is null)
                return;

            results.AddRange(response.Data.Items);

            if (!response.Data.HasNextPage)
                return;

            page++;
        }
    }
}
