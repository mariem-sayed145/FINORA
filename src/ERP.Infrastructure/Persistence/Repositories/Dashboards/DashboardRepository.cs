using ERP.Application.Common;
using ERP.Application.Repositories.Dashboards;
using ERP.Domain.Entities.Billing;
using ERP.Domain.Enums;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using TaskStatus = ERP.Domain.Enums.TaskStatus;

namespace ERP.Infrastructure.Persistence.Repositories.Dashboards;

public class DashboardRepository : IDashboardRepository
{
    private static readonly InvoiceStatus[] OpenInvoiceStatuses =
    [
        InvoiceStatus.Issued,
        InvoiceStatus.PartiallyPaid,
        InvoiceStatus.Overdue
    ];

    private static readonly ExpenseStatus[] CountedExpenseStatuses =
    [
        ExpenseStatus.Submitted,
        ExpenseStatus.Approved,
        ExpenseStatus.Paid
    ];

    private static readonly TaskStatus[] ClosedTaskStatuses =
    [
        TaskStatus.Completed,
        TaskStatus.Cancelled
    ];

    private readonly FinoraDbContext _context;

    public DashboardRepository(FinoraDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<LedgerMonthlyTotal>> GetMonthlyProfitAndLossAsync(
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
                (line.Account.AccountType == LedgerRules.RevenueAccountType ||
                 line.Account.AccountType == LedgerRules.ExpenseAccountType))
            .GroupBy(line => new
            {
                line.JournalEntry.EntryDate.Year,
                line.JournalEntry.EntryDate.Month,
                line.Account.AccountType
            })
            .Select(group => new LedgerMonthlyTotal(
                group.Key.Year,
                group.Key.Month,
                group.Key.AccountType,
                group.Sum(line => line.Debit),
                group.Sum(line => line.Credit)))
            .ToListAsync(cancellationToken);
    }

    public async Task<decimal> GetCashBalanceAsync(
        DateOnly asOf,
        CancellationToken cancellationToken = default)
    {
        var statuses = LedgerRules.EffectiveEntryStatuses;

        var cashLines = _context.JournalEntryLines
            .AsNoTracking()
            .Where(line =>
                line.JournalEntry.EntryDate <= asOf &&
                statuses.Contains(line.JournalEntry.Status) &&
                line.Account.Code.StartsWith(LedgerRules.CashAccountCodePrefix));

        var debit = await cashLines.SumAsync(line => line.Debit, cancellationToken);
        var credit = await cashLines.SumAsync(line => line.Credit, cancellationToken);

        return debit - credit;
    }

    public async Task<ReceivablesSnapshot> GetReceivablesAsync(
        DateOnly asOf,
        CancellationToken cancellationToken = default)
    {
        var openInvoices = _context.Invoices
            .AsNoTracking()
            .Where(invoice => OpenInvoiceStatuses.Contains(invoice.Status));

        var overdueInvoices = openInvoices.Where(invoice => invoice.DueDate < asOf);

        var outstanding = await RemainingBalanceAsync(openInvoices, cancellationToken);
        var overdue = await RemainingBalanceAsync(overdueInvoices, cancellationToken);

        return new ReceivablesSnapshot(outstanding, overdue);
    }

    public async Task<OperationalSnapshot> GetOperationalSnapshotAsync(
        DateOnly from,
        DateOnly to,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var fromUtc = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toExclusiveUtc = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var activeAssignments = await _context.Assignments
            .AsNoTracking()
            .CountAsync(assignment => assignment.Status == AssignmentStatus.InProgress, cancellationToken);

        var tasksDueInPeriod = _context.TaskItems
            .AsNoTracking()
            .Where(task =>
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

        var overdueTasks = await _context.TaskItems
            .AsNoTracking()
            .CountAsync(task =>
                !ClosedTaskStatuses.Contains(task.Status) &&
                task.DueAt != null &&
                task.DueAt < nowUtc,
                cancellationToken);

        return new OperationalSnapshot(
            activeAssignments,
            totalDue,
            completedDue,
            completedOnTime,
            overdueTasks);
    }

    public async Task<IReadOnlyList<InvoiceStatusCount>> GetInvoiceStatusCountsAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
    {
        return await _context.Invoices
            .AsNoTracking()
            .Where(invoice => invoice.IssueDate >= from && invoice.IssueDate <= to)
            .GroupBy(invoice => invoice.Status)
            .Select(group => new InvoiceStatusCount(group.Key, group.Count()))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OverdueInvoiceRow>> GetOverdueInvoicesAsync(
        DateOnly asOf,
        int take,
        CancellationToken cancellationToken = default)
    {
        // Client has a soft-delete filter; an invoice must stay visible even if its client was deactivated.
        var rows = await _context.Invoices
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(invoice => OpenInvoiceStatuses.Contains(invoice.Status) && invoice.DueDate < asOf)
            .Select(invoice => new
            {
                invoice.Id,
                invoice.InvoiceNumber,
                ClientName = invoice.Client.Name,
                invoice.DueDate,
                Remaining = invoice.TotalAmount -
                            invoice.Payments
                                .Where(payment => payment.Status == PaymentStatus.Completed)
                                .Sum(payment => payment.Amount)
            })
            .Where(row => row.Remaining > 0)
            .OrderBy(row => row.DueDate)
            .Take(take)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new OverdueInvoiceRow(row.Id, row.InvoiceNumber, row.ClientName, row.DueDate, row.Remaining))
            .ToList();
    }

    public async Task<IReadOnlyList<RecentPaymentRow>> GetRecentPaymentsAsync(
        DateOnly from,
        DateOnly to,
        int take,
        CancellationToken cancellationToken = default)
    {
        var fromUtc = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toExclusiveUtc = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var rows = await _context.Payments
            .AsNoTracking()
            .Where(payment =>
                payment.Status == PaymentStatus.Completed &&
                payment.PaymentDate >= fromUtc &&
                payment.PaymentDate < toExclusiveUtc)
            .OrderByDescending(payment => payment.PaymentDate)
            .Take(take)
            .Select(payment => new
            {
                payment.Id,
                payment.InvoiceId,
                payment.Invoice.InvoiceNumber,
                payment.Amount,
                payment.PaymentDate,
                payment.Method,
                payment.PaymentReference
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new RecentPaymentRow(
                row.Id,
                row.InvoiceId,
                row.InvoiceNumber,
                row.Amount,
                row.PaymentDate,
                row.Method,
                row.PaymentReference))
            .ToList();
    }

    public async Task<ExpenseSummarySnapshot> GetExpenseSummaryAsync(
        DateOnly from,
        DateOnly to,
        int topCategories,
        CancellationToken cancellationToken = default)
    {
        var expenses = _context.Expenses
            .AsNoTracking()
            .Where(expense =>
                CountedExpenseStatuses.Contains(expense.Status) &&
                expense.ExpenseDate >= from &&
                expense.ExpenseDate <= to);

        var count = await expenses.CountAsync(cancellationToken);
        var amount = await expenses.SumAsync(expense => expense.Amount, cancellationToken);

        // ExpenseCategory has a soft-delete filter; deactivated categories must still appear in the totals.
        var top = await expenses
            .IgnoreQueryFilters()
            .GroupBy(expense => new { expense.ExpenseCategoryId, expense.ExpenseCategory.Name })
            .OrderByDescending(group => group.Sum(expense => expense.Amount))
            .Take(topCategories)
            .Select(group => new
            {
                group.Key.ExpenseCategoryId,
                group.Key.Name,
                Amount = group.Sum(expense => expense.Amount)
            })
            .ToListAsync(cancellationToken);

        return new ExpenseSummarySnapshot(
            count,
            amount,
            top.Select(row => new ExpenseCategoryTotal(row.ExpenseCategoryId, row.Name, row.Amount)).ToList());
    }

    public async Task<TrialBalanceTotals> GetTrialBalanceTotalsAsync(
        DateOnly asOf,
        CancellationToken cancellationToken = default)
    {
        var statuses = LedgerRules.EffectiveEntryStatuses;

        var lines = _context.JournalEntryLines
            .AsNoTracking()
            .Where(line =>
                line.JournalEntry.EntryDate <= asOf &&
                statuses.Contains(line.JournalEntry.Status));

        var debit = await lines.SumAsync(line => line.Debit, cancellationToken);
        var credit = await lines.SumAsync(line => line.Credit, cancellationToken);

        return new TrialBalanceTotals(debit, credit);
    }

    /// <summary>
    /// Remaining balance = invoice totals minus completed payments (BRU-03).
    /// A payment counts only when it is Completed; pending, failed and reversed payments do not reduce the balance.
    /// </summary>
    private static async Task<decimal> RemainingBalanceAsync(
        IQueryable<Invoice> invoices,
        CancellationToken cancellationToken)
    {
        var billed = await invoices.SumAsync(invoice => invoice.TotalAmount, cancellationToken);

        var paid = await invoices
            .SelectMany(invoice => invoice.Payments)
            .Where(payment => payment.Status == PaymentStatus.Completed)
            .SumAsync(payment => payment.Amount, cancellationToken);

        return Math.Max(billed - paid, 0m);
    }

    public async Task<bool> EmployeeExistsAsync(Guid employeeId, CancellationToken cancellationToken = default)
    {
        // Soft-deleted employees are filtered out by the global query filter.
        return await _context.Employees
            .AsNoTracking()
            .AnyAsync(employee => employee.Id == employeeId, cancellationToken);
    }

    public async Task<IReadOnlyList<ManagerAssignmentRow>> GetManagerAssignmentsAsync(
        Guid managerId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Assignments
            .AsNoTracking()
            .Where(assignment =>
                assignment.ManagerId == managerId &&
                assignment.Status != AssignmentStatus.Cancelled)
            .OrderBy(assignment => assignment.DueDate == null)
            .ThenBy(assignment => assignment.DueDate)
            .ThenBy(assignment => assignment.Name)
            .Select(assignment => new ManagerAssignmentRow(
                assignment.Id,
                assignment.Name,
                assignment.Status,
                assignment.Tasks.Count(task => task.Status != TaskStatus.Cancelled),
                assignment.Tasks.Count(task => task.Status == TaskStatus.Completed)))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TaskStatusCount>> GetManagerTaskStatusCountsAsync(
        Guid managerId,
        CancellationToken cancellationToken = default)
    {
        return await _context.TaskItems
            .AsNoTracking()
            .Where(task =>
                task.Assignment.ManagerId == managerId &&
                task.Assignment.Status != AssignmentStatus.Cancelled)
            .GroupBy(task => task.Status)
            .Select(group => new TaskStatusCount(group.Key, group.Count()))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TaskRow>> GetManagerUpcomingDeadlinesAsync(
        Guid managerId,
        DateTime nowUtc,
        int take,
        CancellationToken cancellationToken = default)
    {
        // Employee has a soft-delete filter; a task must stay visible even if its assignee was deactivated.
        var rows = await _context.TaskItems
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(task =>
                task.Assignment.ManagerId == managerId &&
                task.Assignment.Status != AssignmentStatus.Cancelled &&
                !ClosedTaskStatuses.Contains(task.Status) &&
                task.DueAt != null &&
                task.DueAt >= nowUtc)
            .OrderBy(task => task.DueAt)
            .Take(take)
            .Select(task => new
            {
                task.Id,
                task.Title,
                task.AssignmentId,
                AssignmentName = task.Assignment.Name,
                AssigneeFirstName = task.Assignee != null ? task.Assignee.FirstName : null,
                AssigneeLastName = task.Assignee != null ? task.Assignee.LastName : null,
                task.Status,
                task.Priority,
                task.DueAt
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new TaskRow(
                row.Id,
                row.Title,
                row.AssignmentId,
                row.AssignmentName,
                FullName(row.AssigneeFirstName, row.AssigneeLastName),
                row.Status,
                row.Priority,
                row.DueAt))
            .ToList();
    }

    public async Task<IReadOnlyList<WorkloadRow>> GetManagerWorkloadAsync(
        Guid managerId,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var counts = await _context.TaskItems
            .AsNoTracking()
            .Where(task =>
                task.Assignment.ManagerId == managerId &&
                task.Assignment.Status != AssignmentStatus.Cancelled &&
                task.AssigneeId != null &&
                !ClosedTaskStatuses.Contains(task.Status))
            .GroupBy(task => task.AssigneeId)
            .Select(group => new
            {
                EmployeeId = group.Key,
                Open = group.Count(),
                Overdue = group.Count(task => task.DueAt != null && task.DueAt < nowUtc)
            })
            .ToListAsync(cancellationToken);

        var ids = counts.Select(count => count.EmployeeId!.Value).ToList();

        var names = await _context.Employees
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(employee => ids.Contains(employee.Id))
            .Select(employee => new { employee.Id, employee.FirstName, employee.LastName })
            .ToDictionaryAsync(
                employee => employee.Id,
                employee => FullName(employee.FirstName, employee.LastName) ?? string.Empty,
                cancellationToken);

        return counts
            .Select(count => new WorkloadRow(
                count.EmployeeId!.Value,
                names.GetValueOrDefault(count.EmployeeId.Value, string.Empty),
                count.Open,
                count.Overdue))
            .OrderByDescending(row => row.OpenTasks)
            .ThenBy(row => row.Name)
            .ToList();
    }

    public async Task<IReadOnlyList<TaskRow>> GetEmployeeOpenTasksAsync(
        Guid employeeId,
        int take,
        CancellationToken cancellationToken = default)
    {
        var rows = await _context.TaskItems
            .AsNoTracking()
            .Where(task => task.AssigneeId == employeeId && !ClosedTaskStatuses.Contains(task.Status))
            .OrderBy(task => task.DueAt == null)
            .ThenBy(task => task.DueAt)
            .Take(take)
            .Select(task => new
            {
                task.Id,
                task.Title,
                task.AssignmentId,
                AssignmentName = task.Assignment.Name,
                task.Status,
                task.Priority,
                task.DueAt
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new TaskRow(
                row.Id,
                row.Title,
                row.AssignmentId,
                row.AssignmentName,
                null,
                row.Status,
                row.Priority,
                row.DueAt))
            .ToList();
    }

    public async Task<IReadOnlyList<TaskStatusCount>> GetEmployeeTaskStatusCountsAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        return await _context.TaskItems
            .AsNoTracking()
            .Where(task => task.AssigneeId == employeeId)
            .GroupBy(task => task.Status)
            .Select(group => new TaskStatusCount(group.Key, group.Count()))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<NotificationRow>> GetRecentNotificationsAsync(
        Guid userId,
        int take,
        CancellationToken cancellationToken = default)
    {
        return await _context.UserNotifications
            .AsNoTracking()
            .Where(userNotification => userNotification.UserId == userId)
            .OrderByDescending(userNotification => userNotification.CreatedAt)
            .Take(take)
            .Select(userNotification => new NotificationRow(
                userNotification.NotificationId,
                userNotification.Notification.Type,
                userNotification.Notification.Title,
                userNotification.Notification.Message,
                userNotification.IsRead,
                userNotification.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    private static string? FullName(string? firstName, string? lastName)
        => firstName is null ? null : $"{firstName} {lastName}".Trim();
}
