using ERP.Domain.Common;

namespace ERP.Domain.Entities.Accounting;

public class JournalEntryLine : Entity
{
    public Guid JournalEntryId { get; set; }
    public JournalEntry JournalEntry { get; set; } = null!;

    /// <summary>Position of the line inside its entry, starting at 1. Keeps the lines in the order they were entered.</summary>
    public int LineNumber { get; set; }

    public Guid AccountId { get; set; }
    public Account Account { get; set; } = null!;

    public string? Description { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
}