namespace ERP.Application.DTOs.Accounting;

public sealed class SourceLinkDto
{
    /// <summary>The API resource, for example "invoices".</summary>
    public string Resource { get; init; } = string.Empty;

    public Guid Id { get; init; }
}
