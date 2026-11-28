namespace ERP.Application.DTOs.Accounting;

public sealed class LedgerLineDto
{
    public Guid JournalEntryId { get; init; }
    public string EntryNumber { get; init; } = string.Empty;
    public DateOnly EntryDate { get; init; }
    public decimal Debit { get; init; }
    public decimal Credit { get; init; }

    /// <summary>Debit minus credit of the account after this line, counting every line of the account up to it.</summary>
    public decimal RunningBalance { get; init; }

    public string? Description { get; init; }
    public string SourceType { get; init; } = string.Empty;
    public Guid? SourceId { get; init; }
}
