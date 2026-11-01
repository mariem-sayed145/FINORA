using ERP.Domain.Enums;

namespace ERP.Application.DTOs.CRM;

public sealed class OpportunityDto
{
    public Guid Id { get; init; }
    public Guid? LeadId { get; init; }
    public string Name { get; init; } = string.Empty;
    public decimal? ExpectedValue { get; init; }

    public IReadOnlyList<Guid> ServiceInterest { get; init; } = [];

    public OpportunityStage Stage { get; init; }
    public string? LostReason { get; init; }
    public Guid? OwnerId { get; init; }
    public Guid? ConvertedClientId { get; init; }
    public DateTime CreatedAt { get; init; }
    public string Version { get; init; } = string.Empty;
}