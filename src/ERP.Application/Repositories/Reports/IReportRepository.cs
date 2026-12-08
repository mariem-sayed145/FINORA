using ERP.Application.Repositories.Dashboards;

namespace ERP.Application.Repositories.Reports;

public interface IReportRepository
{
    /// <summary>Effective ledger lines of one account type in [from, to], grouped by month and source document.</summary>
    Task<IReadOnlyList<LedgerSourceTotal>> GetLedgerSourceTotalsAsync(
        DateOnly from,
        DateOnly to,
        string accountType,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Every account (optionally of one type) with the debit/credit totals of its effective lines dated
    /// on or before "to", and on or after "from" when given.
    /// </summary>
    Task<IReadOnlyList<AccountTotalRow>> GetAccountTotalsAsync(
        DateOnly? from,
        DateOnly to,
        string? accountType,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CashMovementRow>> GetCashMovementsAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InvoiceAttribution>> GetInvoiceAttributionsAsync(
        IReadOnlyCollection<Guid> invoiceIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InvoiceServiceShare>> GetInvoiceServiceSharesAsync(
        IReadOnlyCollection<Guid> invoiceIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ExpenseAttribution>> GetExpenseAttributionsAsync(
        IReadOnlyCollection<Guid> expenseIds,
        CancellationToken cancellationToken = default);

    Task<CollectionFigures> GetCollectionFiguresAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Invoices issued on or before asOf that still have a balance after the completed payments dated up to asOf.
    /// Draft and cancelled invoices are never included.
    /// </summary>
    Task<IReadOnlyList<ReceivableInvoiceRow>> GetOpenInvoicesAsync(
        DateOnly asOf,
        Guid? clientId,
        CancellationToken cancellationToken = default);

    /// <summary>Debit minus credit of one account over the effective ledger lines dated up to asOf.</summary>
    Task<decimal> GetAccountBalanceAsync(
        string accountCode,
        DateOnly asOf,
        CancellationToken cancellationToken = default);

    /// <summary>Operational counters limited to one manager and/or one employee.</summary>
    Task<OperationalSnapshot> GetOperationalSnapshotAsync(
        DateOnly from,
        DateOnly to,
        DateTime nowUtc,
        Guid? managerId,
        Guid? employeeId,
        CancellationToken cancellationToken = default);

    /// <summary>Open and overdue task counts per assignee, limited to one manager and/or one employee.</summary>
    Task<IReadOnlyList<WorkloadRow>> GetWorkloadAsync(
        Guid? managerId,
        Guid? employeeId,
        DateTime nowUtc,
        CancellationToken cancellationToken = default);

    Task<EmployeePerformanceRow?> GetEmployeePerformanceAsync(
        Guid managerId, Guid employeeId, DateOnly from, DateOnly to,
        CancellationToken cancellationToken = default);
}
