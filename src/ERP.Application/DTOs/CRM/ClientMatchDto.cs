namespace ERP.Application.DTOs.CRM;

public sealed class ClientMatchDto
{
    public Guid ClientId { get; init; }
    public string Name { get; init; } = string.Empty;
    public IReadOnlyList<string> MatchedOn { get; init; } = [];
}