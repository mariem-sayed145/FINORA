using ERP.Domain.Common;
using ERP.Domain.Entities.CRM;
using ERP.Domain.Entities.Operations;
using ERP.Domain.Entities.Organization;
using ERP.Domain.Enums;

namespace ERP.Domain.Entities.Services;

public class Contract : AuditableEntity
{
    public string ContractNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public ContractStatus Status { get; set; } = ContractStatus.Draft ;
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public decimal? ContractValue { get; set; }
    public string? CurrencyCode { get; set; }
    public string? Terms { get; set; }
    public string? TerminationReason { get; set; }

    public Guid ClientId { get; set; }
    public Client Client { get; set; } = null!;

    public Guid? OwnerId { get; set; }
    public Employee? Owner { get; set; }

    public ICollection<ContractService> ContractServices { get; set; } = new List<ContractService>();
    public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();
}
