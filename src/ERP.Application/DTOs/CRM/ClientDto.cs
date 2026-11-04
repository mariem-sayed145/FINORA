namespace ERP.Application.DTOs.CRM;

public sealed class ClientDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? LegalName { get; init; }
    public string? Identifier { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? Address { get; init; }
    public string? Industry { get; init; }
    public bool IsActive { get; init; }
    public Guid? OriginOpportunityId { get; init; }
    public Guid? OwnerId { get; init; }
    public DateTime CreatedAt { get; init; }
    public string Version { get; init; } = string.Empty;
    public int? ContractCount { get; set; }
    public int? InvoiceCount { get; set; }
    public int? OpportunityCount { get; set; }
}
