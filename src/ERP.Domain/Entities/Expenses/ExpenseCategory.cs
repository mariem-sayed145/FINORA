using ERP.Domain.Common;

namespace ERP.Domain.Entities.Expenses;

public class ExpenseCategory : AuditableEntity , ISoftDeletable
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
}