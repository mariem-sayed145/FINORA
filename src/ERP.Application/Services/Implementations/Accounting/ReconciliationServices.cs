using ERP.Application.Common;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Accounting;
using ERP.Application.Repositories.Accounting;
using ERP.Application.Repositories.Reports;
using ERP.Application.Services.Interfaces.Accounting;

namespace ERP.Application.Services.Implementations.Accounting;

/// <summary>
/// E169. Compares what the open invoices say is owed with the balance of the receivable account. It uses the
/// same two figures as the accounts receivable report, so the two always agree.
/// </summary>
public class ReconciliationServices : IReconciliationServices
{
    private readonly ILedgerRepository _ledger;
    private readonly IReportRepository _reports;
    private readonly TimeProvider _clock;

    public ReconciliationServices(ILedgerRepository ledger, IReportRepository reports, TimeProvider clock)
    {
        _ledger = ledger;
        _reports = reports;
        _clock = clock;
    }

    public async Task<GenericResult<ReconciliationDto>> ReconcileAsync(
        GetReconciliationQueryDto query,
        CancellationToken cancellationToken = default)
    {
        // Without the receivable account there is nothing to compare with (the mapping is still TBD, OQ-11).
        if (!await _ledger.ActiveAccountExistsAsync(LedgerRules.ReceivableAccountCode, cancellationToken))
            return GenericResult<ReconciliationDto>.Failure(LedgerErrors.ReceivableMappingNotConfigured);

        var asOf = query.AsOfDate ?? DateOnly.FromDateTime(_clock.GetUtcNow().UtcDateTime);

        var invoices = await _reports.GetOpenInvoicesAsync(asOf, null, cancellationToken);
        var invoiceOpen = invoices.Sum(invoice => invoice.TotalAmount - invoice.PaidAmount);

        var ledgerBalance = await _reports.GetAccountBalanceAsync(
            LedgerRules.ReceivableAccountCode, asOf, cancellationToken);

        var difference = invoiceOpen - ledgerBalance;

        return GenericResult<ReconciliationDto>.Success(new ReconciliationDto
        {
            AsOfDate = asOf,
            InvoiceOpenBalanceTotal = invoiceOpen,
            ReceivableLedgerBalance = ledgerBalance,
            Difference = difference,
            IsReconciled = difference == 0m
        });
    }
}
