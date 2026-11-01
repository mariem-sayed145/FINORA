namespace ERP.Application.DTOs.CRM;

public sealed class ConversionResultDto
{
    public Guid ClientId { get; init; }
    public Guid OpportunityId { get; init; }
    public bool ClientCreated { get; init; }
}
