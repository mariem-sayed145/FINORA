namespace ERP.Application.Repositories.Reports;

/// <summary>Debit/credit totals of effective ledger lines for one month and one source document.</summary>
public sealed record LedgerSourceTotal(
    int Year,
    int Month,
    string SourceType,
    Guid? SourceId,
    decimal Debit,
    decimal Credit);

/// <summary>Debit/credit totals of one account over a period (zero totals are included).</summary>
public sealed record AccountTotalRow(
    Guid AccountId,
    string Code,
    string Name,
    string Type,
    decimal Debit,
    decimal Credit);

/// <summary>Debit/credit totals of the cash accounts on one entry date.</summary>
public sealed record CashMovementRow(DateOnly Date, decimal Debit, decimal Credit);

public sealed record InvoiceAttribution(
    Guid InvoiceId,
    Guid ClientId,
    string ClientName,
    Guid? ContractId,
    string? ContractNumber);

/// <summary>Part of an invoice that belongs to a service (null service = lines without a contract service).</summary>
public sealed record InvoiceServiceShare(
    Guid InvoiceId,
    Guid? ServiceId,
    string? ServiceName,
    decimal Amount);

public sealed record ExpenseAttribution(
    Guid ExpenseId,
    Guid CategoryId,
    string CategoryName,
    Guid? ContractId,
    string? ContractNumber,
    Guid? AssignmentId,
    string? AssignmentName,
    Guid? DepartmentId);

/// <summary>An open invoice with what was paid on it up to a date.</summary>
public sealed record ReceivableInvoiceRow(
    Guid InvoiceId,
    string InvoiceNumber,
    Guid ClientId,
    string ClientName,
    DateOnly IssueDate,
    DateOnly DueDate,
    decimal TotalAmount,
    decimal PaidAmount);

/// <summary>Invoiced and collected amounts of a period, used for the collection rate.</summary>
public sealed record CollectionFigures(decimal Invoiced, decimal Collected);

/// <summary>Aggregated completed-task and approved-timesheet metrics for one employee.</summary>
public sealed record EmployeePerformanceRow(
    Guid EmployeeId, int CompletedTasks, int OnTimeTasks, int OverdueTasks, decimal LoggedHours);
