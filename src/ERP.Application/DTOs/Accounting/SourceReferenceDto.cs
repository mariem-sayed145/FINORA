namespace ERP.Application.DTOs.Accounting;

/// <summary>The business transaction a journal entry was generated from (E164).</summary>
public sealed class SourceReferenceDto
{
    /// <summary>Invoice, Payment, Expense or Manual.</summary>
    public string SourceType { get; init; } = string.Empty;

    public Guid? SourceId { get; init; }

    /// <summary>A readable reference, such as the invoice number. For a manual entry it is the entry's own reference.</summary>
    public string DisplayReference { get; init; } = string.Empty;

    /// <summary>Where to open the source. Null for a manual entry.</summary>
    public SourceLinkDto? Link { get; init; }
}
