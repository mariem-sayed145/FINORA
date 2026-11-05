using ERP.Domain.Enums;

namespace ERP.Application.DTOs.Services;

public sealed class ContractedServiceDto
{
    public Guid Id { get; init; }
    public Guid ContractId { get; init; }
    public Guid ServiceId { get; init; }
    public string ServiceName { get; init; } = string.Empty;
    public string? Description { get; init; }
    public decimal? Price { get; init; }
    public string? BillingBasis { get; init; }
    public ContractedServiceStatus Status { get; init; }
    public string Version { get; init; } = string.Empty;
}
