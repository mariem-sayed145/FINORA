using ERP.Domain.Common;
using ERP.Domain.Entities.Operations;
using ERP.Domain.Entities.Organization;
using ERP.Domain.Entities.Services;
using ERP.Domain.Enums;

namespace ERP.Domain.Entities.Expenses;

public class Expense : AuditableEntity
{
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? CurrencyCode { get; set; }
    public DateOnly ExpenseDate { get; set; }
    public ExpenseStatus Status { get; set; } = ExpenseStatus.Draft;
    public string? ReceiptStorageKey { get; set; }
    public string? Notes { get; set; }

    public Guid ExpenseCategoryId { get; set; }
    public ExpenseCategory ExpenseCategory { get; set; } = null!;

    public Guid? EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public Guid? ContractId { get; set; }
    public Contract? Contract { get; set; }

    public Guid? AssignmentId { get; set; }
    public Assignment? Assignment { get; set; }
}