using ERP.Domain.Common;
using ERP.Domain.Entities.Operations;
using ERP.Domain.Enums;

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
    public ContractedServiceStatus Status { get; set; } = ContractedServiceStatus.Pending;
    public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();
}
