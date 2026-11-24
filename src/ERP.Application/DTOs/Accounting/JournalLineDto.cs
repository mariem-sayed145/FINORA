namespace ERP.Application.DTOs.Accounting;

public sealed class JournalLineDto
{
    public Guid Id { get; init; }
    public int LineNumber { get; init; }
    public Guid AccountId { get; init; }
    public string AccountCode { get; init; } = string.Empty;
    public decimal Debit { get; init; }
    public decimal Credit { get; init; }
    public string? Description { get; init; }
}
