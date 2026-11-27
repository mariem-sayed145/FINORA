namespace ERP.Application.DTOs.Reports;

public sealed class GetRevenueReportQueryDto
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public Guid? ClientId { get; init; }
    public Guid? ServiceId { get; init; }
    public Guid? ContractId { get; init; }

    /// <summary>Client, Service, Contract or Month. Empty means no breakdown.</summary>
    public string? GroupBy { get; init; }
}
