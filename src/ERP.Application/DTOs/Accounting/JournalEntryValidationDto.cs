namespace ERP.Application.DTOs.Accounting;

/// <summary>Result of E157. Checking changes nothing, an invalid entry is still a 200.</summary>
public sealed class JournalEntryValidationDto
{
    public bool IsValid { get; init; }
    public bool IsBalanced { get; init; }
    public decimal Difference { get; init; }
    public IReadOnlyList<JournalValidationIssueDto> Errors { get; init; } = [];
}
