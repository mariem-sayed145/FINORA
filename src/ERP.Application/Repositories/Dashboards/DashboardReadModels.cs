using ERP.Domain.Enums;
using TaskStatus = ERP.Domain.Enums.TaskStatus;

namespace ERP.Application.Repositories.Dashboards;

/// <summary>Debit/credit totals of posted ledger lines for one month and one account type.</summary>
public sealed record LedgerMonthlyTotal(
    int Year,
    int Month,
    string AccountType,
    decimal Debit,
    decimal Credit);

/// <summary>Open (unpaid) invoice balances at a point in time.</summary>
public sealed record ReceivablesSnapshot(
    decimal Outstanding,
    decimal Overdue);

/// <summary>Raw operational counters; rates are derived in the service.</summary>
public sealed record OperationalSnapshot(
    int ActiveAssignments,
    int TasksDueInPeriod,
    int CompletedTasksDueInPeriod,
    int CompletedOnTimeTasksDueInPeriod,
    int OverdueTasks);

/// <summary>Number of invoices that have a given status.</summary>
public sealed record InvoiceStatusCount(InvoiceStatus Status, int Count);

/// <summary>An open invoice that is past its due date.</summary>
public sealed record OverdueInvoiceRow(
    Guid InvoiceId,
    string InvoiceNumber,
    string ClientName,
    DateOnly DueDate,
    decimal RemainingBalance);

/// <summary>A completed payment, with the number of the invoice it belongs to.</summary>
public sealed record RecentPaymentRow(
    Guid PaymentId,
    Guid InvoiceId,
    string InvoiceNumber,
    decimal Amount,
    DateTime PaymentDate,
    string Method,
    string Reference);

public sealed record ExpenseCategoryTotal(Guid CategoryId, string Name, decimal Amount);

/// <summary>Expense records counted in the period, plus the biggest categories.</summary>
public sealed record ExpenseSummarySnapshot(
    int Count,
    decimal Amount,
    IReadOnlyList<ExpenseCategoryTotal> TopCategories);

/// <summary>Sum of all debit and credit amounts of the effective ledger lines.</summary>
public sealed record TrialBalanceTotals(decimal Debit, decimal Credit);

public sealed record ManagerAssignmentRow(
    Guid Id,
    string Name,
    AssignmentStatus Status,
    int TotalTasks,
    int CompletedTasks);

public sealed record TaskStatusCount(TaskStatus Status, int Count);

public sealed record TaskRow(
    Guid TaskId,
    string Title,
    Guid AssignmentId,
    string AssignmentName,
    string? AssigneeName,
    TaskStatus Status,
    TaskPriority Priority,
    DateTime? DueAt);

public sealed record WorkloadRow(Guid EmployeeId, string Name, int OpenTasks, int OverdueTasks);

public sealed record NotificationRow(
    Guid Id,
    string Type,
    string Title,
    string Message,
    bool IsRead,
    DateTime CreatedAt);
