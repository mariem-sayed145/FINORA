using ERP.Domain.Common;

namespace ERP.Domain.Entities.Services;

public class ContractService : AuditableEntity
{
    public Guid ContractId { get; set; }
    public Contract Contract { get; set; } = null!;

    public Guid ServiceId { get; set; }
    public Service Service { get; set; } = null!;

    public decimal? AgreedPrice { get; set; }
    public string? BillingBasis { get; set; }
    public string? Description { get; set; }
}