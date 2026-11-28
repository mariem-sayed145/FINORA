namespace ERP.Application.DTOs.Accounting;

public sealed class JournalEntryDto
{
    public Guid Id { get; init; }
    public string EntryNumber { get; init; } = string.Empty;
    public DateOnly EntryDate { get; init; }
    public string? Reference { get; init; }
    public string? Description { get; init; }

    /// <summary>Draft, Posted or Reversed.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>Invoice, Payment, Expense or Manual.</summary>
    public string SourceType { get; init; } = string.Empty;

    public Guid? SourceId { get; init; }
    public decimal TotalDebit { get; init; }
    public decimal TotalCredit { get; init; }
    public bool IsBalanced { get; init; }

    /// <summary>The gap between total debit and total credit, never negative. Zero when the entry is balanced.</summary>
    public decimal Difference { get; init; }

    /// <summary>Set on a reversing entry: the entry it cancels.</summary>
    public Guid? ReversesEntryId { get; init; }

    /// <summary>Set on a reversed entry: the entry that cancels it.</summary>
    public Guid? ReversedByEntryId { get; init; }

    public IReadOnlyList<JournalLineDto> Lines { get; init; } = [];
    public Guid? CreatedBy { get; init; }
    public DateTime? PostedAt { get; init; }

    /// <summary>Concurrency token. Send it back unchanged when editing, deleting, posting or reversing.</summary>
    public string Version { get; init; } = string.Empty;
}
