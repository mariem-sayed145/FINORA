using ERP.Domain.Common;

namespace ERP.Domain.Entities.Accounting;

public class JournalEntry : AuditableEntity
{
    public string EntryNumber { get; set; } = string.Empty;
    public DateOnly EntryDate { get; set; }
    public string Status { get; set; } = "Draft";
    public string SourceType { get; set; } = "Manual";
    public Guid? SourceId { get; set; }
    public string? Description { get; set; }
    public string? Reference { get; set; }
    public string? ManualEntryReason { get; set; }

    public DateTime? PostedAt { get; set; }
    public Guid? PostedBy { get; set; }

    public Guid? ReversalOfJournalEntryId { get; set; }
    public JournalEntry? ReversalOfJournalEntry { get; set; }
    public ICollection<JournalEntry> Reversals { get; set; } = new List<JournalEntry>();

    public ICollection<JournalEntryLine> Lines { get; set; } = new List<JournalEntryLine>();
}