using ERP.Domain.Common;

namespace ERP.Domain.Entities.Accounting;

public class JournalEntryLine : Entity
{
    public Guid JournalEntryId { get; set; }
    public JournalEntry JournalEntry { get; set; } = null!;

    public Guid AccountId { get; set; }
    public Account Account { get; set; } = null!;

    public string? Description { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
}