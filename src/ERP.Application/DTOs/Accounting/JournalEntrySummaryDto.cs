namespace ERP.Application.DTOs.Accounting;

/// <summary>One row of the journal entry list (E152). The lines are fetched with the single-entry endpoint.</summary>
public sealed class JournalEntrySummaryDto
{
    public Guid Id { get; init; }
    public string EntryNumber { get; init; } = string.Empty;
    public DateOnly EntryDate { get; init; }
    public string? Reference { get; init; }
    public string? Description { get; init; }
    public string Status { get; init; } = string.Empty;
    public string SourceType { get; init; } = string.Empty;
    public Guid? SourceId { get; init; }
    public decimal TotalDebit { get; init; }
    public decimal TotalCredit { get; init; }
    public bool IsBalanced { get; init; }
    public int LineCount { get; init; }
    public Guid? CreatedBy { get; init; }
    public DateTime? PostedAt { get; init; }
    public string Version { get; init; } = string.Empty;
}
