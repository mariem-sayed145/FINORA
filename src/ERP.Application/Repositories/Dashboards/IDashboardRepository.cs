namespace ERP.Application.Repositories.Dashboards;

/// <summary>
/// Read-only aggregate queries used by the dashboards.
/// Money comes from the posted ledger (SRS-ACC-001); nothing here writes data.
/// </summary>
public interface IDashboardRepository
{
    /// <summary>Revenue and expense ledger totals per month for entries dated within [from, to].</summary>
    Task<IReadOnlyList<LedgerMonthlyTotal>> GetMonthlyProfitAndLossAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default);

    /// <summary>Cash account balance (debit minus credit) of posted entries dated on or before asOf.</summary>
    Task<decimal> GetCashBalanceAsync(
        DateOnly asOf,
        CancellationToken cancellationToken = default);

    /// <summary>Outstanding and overdue balances of open invoices as of the given day.</summary>
    Task<ReceivablesSnapshot> GetReceivablesAsync(
        DateOnly asOf,
        CancellationToken cancellationToken = default);

    /// <summary>Operational counters for tasks due within [from, to] plus current snapshots.</summary>
    Task<OperationalSnapshot> GetOperationalSnapshotAsync(
        DateOnly from,
        DateOnly to,
        DateTime nowUtc,
        CancellationToken cancellationToken = default);

    /// <summary>Invoices issued within [from, to], counted per status.</summary>
    Task<IReadOnlyList<InvoiceStatusCount>> GetInvoiceStatusCountsAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default);

    /// <summary>Open invoices with a due date before asOf and a remaining balance, oldest due date first.</summary>
    Task<IReadOnlyList<OverdueInvoiceRow>> GetOverdueInvoicesAsync(
        DateOnly asOf,
        int take,
        CancellationToken cancellationToken = default);

    /// <summary>Latest completed payments dated within [from, to], newest first.</summary>
    Task<IReadOnlyList<RecentPaymentRow>> GetRecentPaymentsAsync(
        DateOnly from,
        DateOnly to,
        int take,
        CancellationToken cancellationToken = default);

    /// <summary>Expense records (Submitted, Approved or Paid) dated within [from, to].</summary>
    Task<ExpenseSummarySnapshot> GetExpenseSummaryAsync(
        DateOnly from,
        DateOnly to,
        int topCategories,
        CancellationToken cancellationToken = default);

    /// <summary>Total debit and credit of posted entries dated on or before asOf.</summary>
    Task<TrialBalanceTotals> GetTrialBalanceTotalsAsync(
        DateOnly asOf,
        CancellationToken cancellationToken = default);

    Task<bool> EmployeeExistsAsync(Guid employeeId, CancellationToken cancellationToken = default);

    /// <summary>Non-cancelled assignments managed by the employee, with their task counts (cancelled tasks excluded).</summary>
    Task<IReadOnlyList<ManagerAssignmentRow>> GetManagerAssignmentsAsync(
        Guid managerId,
        CancellationToken cancellationToken = default);

    /// <summary>Task count per status over all tasks of the manager's non-cancelled assignments.</summary>
    Task<IReadOnlyList<TaskStatusCount>> GetManagerTaskStatusCountsAsync(
        Guid managerId,
        CancellationToken cancellationToken = default);

    /// <summary>Open tasks of the manager's assignments with a due date at or after nowUtc, soonest first.</summary>
    Task<IReadOnlyList<TaskRow>> GetManagerUpcomingDeadlinesAsync(
        Guid managerId,
        DateTime nowUtc,
        int take,
        CancellationToken cancellationToken = default);

    /// <summary>Open (and overdue) task counts per assignee over the manager's non-cancelled assignments.</summary>
    Task<IReadOnlyList<WorkloadRow>> GetManagerWorkloadAsync(
        Guid managerId,
        DateTime nowUtc,
        CancellationToken cancellationToken = default);

    /// <summary>The employee's open tasks, soonest due first (tasks without a due date last).</summary>
    Task<IReadOnlyList<TaskRow>> GetEmployeeOpenTasksAsync(
        Guid employeeId,
        int take,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TaskStatusCount>> GetEmployeeTaskStatusCountsAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default);

    /// <summary>Latest notifications received by the user, newest first.</summary>
    Task<IReadOnlyList<NotificationRow>> GetRecentNotificationsAsync(
        Guid userId,
        int take,
        CancellationToken cancellationToken = default);
}
