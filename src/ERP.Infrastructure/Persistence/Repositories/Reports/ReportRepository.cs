using ERP.Application.Common;
using ERP.Application.Repositories.Dashboards;
using ERP.Application.Repositories.Reports;
using ERP.Domain.Enums;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using TaskStatus = ERP.Domain.Enums.TaskStatus;

namespace ERP.Infrastructure.Persistence.Repositories.Reports;

public class ReportRepository : IReportRepository
{
    private static readonly InvoiceStatus[] BilledInvoiceStatuses =
    [
        InvoiceStatus.Issued,
        InvoiceStatus.PartiallyPaid,
        InvoiceStatus.Paid,
        InvoiceStatus.Overdue
    ];

    private static readonly TaskStatus[] ClosedTaskStatuses =
    [
        TaskStatus.Completed,
        TaskStatus.Cancelled
    ];

    private readonly FinoraDbContext _context;

    public ReportRepository(FinoraDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<LedgerSourceTotal>> GetLedgerSourceTotalsAsync(
        DateOnly from,
        DateOnly to,
        string accountType,
        CancellationToken cancellationToken = default)
    {
        var statuses = LedgerRules.EffectiveEntryStatuses;

        return await _context.JournalEntryLines
            .AsNoTracking()
            .Where(line =>
                line.JournalEntry.EntryDate >= from &&
                line.JournalEntry.EntryDate <= to &&
                statuses.Contains(line.JournalEntry.Status) &&
                line.Account.AccountType == accountType)
            .GroupBy(line => new
            {
                line.JournalEntry.EntryDate.Year,
                line.JournalEntry.EntryDate.Month,
                line.JournalEntry.SourceType,
                line.JournalEntry.SourceId
            })
            .Select(group => new LedgerSourceTotal(
                group.Key.Year,
                group.Key.Month,
                group.Key.SourceType,
                group.Key.SourceId,
                group.Sum(line => line.Debit),
                group.Sum(line => line.Credit)))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AccountTotalRow>> GetAccountTotalsAsync(
        DateOnly? from,
        DateOnly to,
        string? accountType,
        CancellationToken cancellationToken = default)
    {
        var statuses = LedgerRules.EffectiveEntryStatuses;

        var accounts = await _context.Accounts
            .AsNoTracking()
            .Where(account => accountType == null || account.AccountType == accountType)
            .Select(account => new { account.Id, account.Code, account.Name, account.AccountType })
            .ToListAsync(cancellationToken);

        var totals = await _context.JournalEntryLines
            .AsNoTracking()
            .Where(line =>
                (from == null || line.JournalEntry.EntryDate >= from) &&
                line.JournalEntry.EntryDate <= to &&
                statuses.Contains(line.JournalEntry.Status) &&
                (accountType == null || line.Account.AccountType == accountType))
            .GroupBy(line => line.AccountId)
            .Select(group => new
            {
                AccountId = group.Key,
                Debit = group.Sum(line => line.Debit),
                Credit = group.Sum(line => line.Credit)
            })
            .ToDictionaryAsync(item => item.AccountId, cancellationToken);

        return accounts
            .Select(account =>
            {
                totals.TryGetValue(account.Id, out var total);
                return new AccountTotalRow(
                    account.Id,
                    account.Code,
                    account.Name,
                    account.AccountType,
                    total?.Debit ?? 0m,
                    total?.Credit ?? 0m);
            })
            .ToList();
    }

    public async Task<IReadOnlyList<CashMovementRow>> GetCashMovementsAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
    {
        var statuses = LedgerRules.EffectiveEntryStatuses;

        return await _context.JournalEntryLines
            .AsNoTracking()
            .Where(line =>
                line.JournalEntry.EntryDate >= from &&
                line.JournalEntry.EntryDate <= to &&
                statuses.Contains(line.JournalEntry.Status) &&
                line.Account.Code.StartsWith(LedgerRules.CashAccountCodePrefix))
            .GroupBy(line => line.JournalEntry.EntryDate)
            .Select(group => new CashMovementRow(
                group.Key,
                group.Sum(line => line.Debit),
                group.Sum(line => line.Credit)))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<InvoiceAttribution>> GetInvoiceAttributionsAsync(
        IReadOnlyCollection<Guid> invoiceIds,
        CancellationToken cancellationToken = default)
    {
        // Client has a soft-delete filter; revenue must stay attributed to a deactivated client.
        var rows = await _context.Invoices
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(invoice => invoiceIds.Contains(invoice.Id))
            .Select(invoice => new
            {
                invoice.Id,
                invoice.ClientId,
                ClientName = invoice.Client.Name,
                invoice.ContractId,
                ContractNumber = invoice.Contract != null ? invoice.Contract.ContractNumber : null
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new InvoiceAttribution(row.Id, row.ClientId, row.ClientName, row.ContractId, row.ContractNumber))
            .ToList();
    }

    public async Task<IReadOnlyList<InvoiceServiceShare>> GetInvoiceServiceSharesAsync(
        IReadOnlyCollection<Guid> invoiceIds,
        CancellationToken cancellationToken = default)
    {
        var amounts = await _context.InvoiceLines
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(line => invoiceIds.Contains(line.InvoiceId))
            .GroupBy(line => new
            {
                line.InvoiceId,
                ServiceId = line.ContractService != null ? (Guid?)line.ContractService.ServiceId : null
            })
            .Select(group => new
            {
                group.Key.InvoiceId,
                group.Key.ServiceId,
                Amount = group.Sum(line => line.LineTotal)
            })
            .ToListAsync(cancellationToken);

        var serviceIds = amounts
            .Where(item => item.ServiceId != null)
            .Select(item => item.ServiceId!.Value)
            .Distinct()
            .ToList();

        var names = await _context.Services
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(service => serviceIds.Contains(service.Id))
            .Select(service => new { service.Id, service.Name })
            .ToDictionaryAsync(service => service.Id, service => service.Name, cancellationToken);

        return amounts
            .Select(item => new InvoiceServiceShare(
                item.InvoiceId,
                item.ServiceId,
                item.ServiceId is { } serviceId ? names.GetValueOrDefault(serviceId) : null,
                item.Amount))
            .ToList();
    }

    public async Task<IReadOnlyList<ExpenseAttribution>> GetExpenseAttributionsAsync(
        IReadOnlyCollection<Guid> expenseIds,
        CancellationToken cancellationToken = default)
    {
        // ExpenseCategory and Employee have soft-delete filters; old expenses must keep their labels.
        var rows = await _context.Expenses
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(expense => expenseIds.Contains(expense.Id))
            .Select(expense => new
            {
                expense.Id,
                expense.ExpenseCategoryId,
                CategoryName = expense.ExpenseCategory.Name,
                expense.ContractId,
                ContractNumber = expense.Contract != null ? expense.Contract.ContractNumber : null,
                expense.AssignmentId,
                AssignmentName = expense.Assignment != null ? expense.Assignment.Name : null,
                DepartmentId = expense.Employee != null ? (Guid?)expense.Employee.DepartmentId : null
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new ExpenseAttribution(
                row.Id,
                row.ExpenseCategoryId,
                row.CategoryName,
                row.ContractId,
                row.ContractNumber,
                row.AssignmentId,
                row.AssignmentName,
                row.DepartmentId))
            .ToList();
    }

    public async Task<CollectionFigures> GetCollectionFiguresAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
    {
        var fromUtc = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toExclusiveUtc = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var invoiced = await _context.Invoices
            .AsNoTracking()
            .Where(invoice =>
                BilledInvoiceStatuses.Contains(invoice.Status) &&
                invoice.IssueDate >= from &&
                invoice.IssueDate <= to)
            .SumAsync(invoice => invoice.TotalAmount, cancellationToken);

        var collected = await _context.Payments
            .AsNoTracking()
            .Where(payment =>
                payment.Status == PaymentStatus.Completed &&
                payment.PaymentDate >= fromUtc &&
                payment.PaymentDate < toExclusiveUtc)
            .SumAsync(payment => payment.Amount, cancellationToken);

        return new CollectionFigures(invoiced, collected);
    }

    public async Task<IReadOnlyList<ReceivableInvoiceRow>> GetOpenInvoicesAsync(
        DateOnly asOf,
        Guid? clientId,
        CancellationToken cancellationToken = default)
    {
        var paidUntilExclusiveUtc = asOf.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        // Client has a soft-delete filter; an unpaid invoice must stay visible even if its client was deactivated.
        var rows = await _context.Invoices
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(invoice =>
                BilledInvoiceStatuses.Contains(invoice.Status) &&
                invoice.IssueDate <= asOf &&
                (clientId == null || invoice.ClientId == clientId))
            .Select(invoice => new
            {
                invoice.Id,
                invoice.InvoiceNumber,
                invoice.ClientId,
                ClientName = invoice.Client.Name,
                invoice.IssueDate,
                invoice.DueDate,
                invoice.TotalAmount,
                Paid = invoice.Payments
                    .Where(payment =>
                        payment.Status == PaymentStatus.Completed &&
                        payment.PaymentDate < paidUntilExclusiveUtc)
                    .Sum(payment => payment.Amount)
            })
            .Where(row => row.TotalAmount - row.Paid > 0)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new ReceivableInvoiceRow(
                row.Id,
                row.InvoiceNumber,
                row.ClientId,
                row.ClientName,
                row.IssueDate,
                row.DueDate,
                row.TotalAmount,
                row.Paid))
            .ToList();
    }

    public async Task<decimal> GetAccountBalanceAsync(
        string accountCode,
        DateOnly asOf,
        CancellationToken cancellationToken = default)
    {
        var statuses = LedgerRules.EffectiveEntryStatuses;

        var lines = _context.JournalEntryLines
            .AsNoTracking()
            .Where(line =>
                line.Account.Code == accountCode &&
                line.JournalEntry.EntryDate <= asOf &&
                statuses.Contains(line.JournalEntry.Status));

        var debit = await lines.SumAsync(line => line.Debit, cancellationToken);
        var credit = await lines.SumAsync(line => line.Credit, cancellationToken);

        return debit - credit;
    }

    public async Task<OperationalSnapshot> GetOperationalSnapshotAsync(
        DateOnly from,
        DateOnly to,
        DateTime nowUtc,
        Guid? managerId,
        Guid? employeeId,
        CancellationToken cancellationToken = default)
    {
        var fromUtc = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toExclusiveUtc = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var scopedTasks = _context.TaskItems
            .AsNoTracking()
            .Where(task =>
                (managerId == null || task.Assignment.ManagerId == managerId) &&
                (employeeId == null || task.AssigneeId == employeeId));

        var activeAssignments = await _context.Assignments
            .AsNoTracking()
            .Where(assignment =>
                assignment.Status == AssignmentStatus.InProgress &&
                (managerId == null || assignment.ManagerId == managerId) &&
                (employeeId == null || assignment.Tasks.Any(task => task.AssigneeId == employeeId)))
            .CountAsync(cancellationToken);

        // Same definitions as the dashboards' operational KPIs (AC-17); keep the two in step.
        var tasksDueInPeriod = scopedTasks.Where(task =>
            task.Status != TaskStatus.Cancelled &&
            task.DueAt >= fromUtc &&
            task.DueAt < toExclusiveUtc);

        var totalDue = await tasksDueInPeriod.CountAsync(cancellationToken);

        var completedDue = await tasksDueInPeriod
            .CountAsync(task => task.Status == TaskStatus.Completed, cancellationToken);

        var completedOnTime = await tasksDueInPeriod
            .CountAsync(task =>
                task.Status == TaskStatus.Completed &&
                task.CompletedAt != null &&
                task.CompletedAt <= task.DueAt,
                cancellationToken);

        var overdueTasks = await scopedTasks
            .CountAsync(task =>
                !ClosedTaskStatuses.Contains(task.Status) &&
                task.DueAt != null &&
                task.DueAt < nowUtc,
                cancellationToken);

        return new OperationalSnapshot(activeAssignments, totalDue, completedDue, completedOnTime, overdueTasks);
    }

    public async Task<IReadOnlyList<WorkloadRow>> GetWorkloadAsync(
        Guid? managerId,
        Guid? employeeId,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var counts = await _context.TaskItems
            .AsNoTracking()
            .Where(task =>
                task.AssigneeId != null &&
                !ClosedTaskStatuses.Contains(task.Status) &&
                (managerId == null || task.Assignment.ManagerId == managerId) &&
                (employeeId == null || task.AssigneeId == employeeId))
            .GroupBy(task => task.AssigneeId)
            .Select(group => new
            {
                EmployeeId = group.Key,
                Open = group.Count(),
                Overdue = group.Count(task => task.DueAt != null && task.DueAt < nowUtc)
            })
            .ToListAsync(cancellationToken);

        var ids = counts.Select(count => count.EmployeeId!.Value).ToList();

        // Employee has a soft-delete filter; a deactivated employee's open tasks must still be named.
        var names = await _context.Employees
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(employee => ids.Contains(employee.Id))
            .Select(employee => new { employee.Id, employee.FirstName, employee.LastName })
            .ToDictionaryAsync(
                employee => employee.Id,
                employee => $"{employee.FirstName} {employee.LastName}".Trim(),
                cancellationToken);

        return counts
            .Select(count => new WorkloadRow(
                count.EmployeeId!.Value,
                names.GetValueOrDefault(count.EmployeeId.Value, string.Empty),
                count.Open,
                count.Overdue))
            .OrderByDescending(row => row.OpenTasks)
            .ThenBy(row => row.Name, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Aggregates completed task and approved timesheet metrics for an employee in a manager's team.</summary>
    /// <param name="managerId">Manager whose team limits the data scope.</param>
    /// <param name="employeeId">Employee to summarize.</param>
    /// <param name="from">Inclusive period start date.</param>
    /// <param name="to">Inclusive period end date.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The employee metrics, or <see langword="null"/> when the employee is outside that manager's team.</returns>
    public async Task<EmployeePerformanceRow?> GetEmployeePerformanceAsync(
        Guid managerId, Guid employeeId, DateOnly from, DateOnly to,
        CancellationToken cancellationToken = default)
    {
        var fromUtc = from.ToDateTime(TimeOnly.MinValue);
        var toExclusiveUtc = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var tasks = _context.TaskItems.AsNoTracking().Where(task =>
            task.AssigneeId == employeeId && task.Assignment.ManagerId == managerId);

        if (!await _context.Employees.AsNoTracking().AnyAsync(employee => employee.Id == employeeId, cancellationToken))
            return null;

        // Hide employees outside the manager's assignment scope (including employees with no team task).
        if (!await tasks.AnyAsync(cancellationToken))
            return null;

        var completed = await tasks.Where(task => task.Status == TaskStatus.Completed &&
                task.CompletedAt >= fromUtc && task.CompletedAt < toExclusiveUtc)
            .Select(task => new { task.DueAt, task.CompletedAt })
            .ToListAsync(cancellationToken);
        var overdue = await tasks.CountAsync(task => task.DueAt != null && task.DueAt < toExclusiveUtc &&
            (task.Status != TaskStatus.Completed || task.CompletedAt > task.DueAt) &&
            task.Status != TaskStatus.Cancelled, cancellationToken);
        var hours = await _context.Timesheets.AsNoTracking()
            .Where(sheet => sheet.EmployeeId == employeeId && sheet.Status == TimesheetStatus.Approved &&
                sheet.WorkDate >= from && sheet.WorkDate <= to &&
                sheet.TaskItem.Assignment.ManagerId == managerId)
            .SumAsync(sheet => (decimal?)sheet.Hours, cancellationToken) ?? 0m;

        return new EmployeePerformanceRow(employeeId, completed.Count,
            completed.Count(item => item.DueAt is not null && item.CompletedAt <= item.DueAt),
            overdue, hours);
    }
}
