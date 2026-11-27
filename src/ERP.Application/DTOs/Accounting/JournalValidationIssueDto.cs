namespace ERP.Application.DTOs.Accounting;

public sealed class JournalValidationIssueDto
{
    public string Code { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;

    /// <summary>The line the problem is on, when it belongs to one line.</summary>
    public int? LineNumber { get; init; }
}
