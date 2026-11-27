using ERP.Domain.Enums;

namespace ERP.Application.DTOs.Services;

public sealed class ContractDto
{
    public Guid Id { get; init; }
    public string ContractNumber { get; init; } = string.Empty;
    public Guid ClientId { get; init; }
    public Guid? OwnerId { get; init; }
    public string Title { get; init; } = string.Empty;
    public DateOnly StartDate { get; init; }
    public DateOnly? EndDate { get; init; }
    public decimal? Value { get; init; }
    public string? Terms { get; init; }
    public ContractStatus Status { get; init; }
    public string? TerminationReason { get; init; }
    public IReadOnlyList<ContractedServiceDto> Services { get; init; } = [];
    public DateTime CreatedAt { get; init; }
    public string Version { get; init; } = string.Empty;
}
