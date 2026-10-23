using ERP.Domain.Common;
using ERP.Domain.Entities.Organization;
using ERP.Domain.Enums;

namespace ERP.Domain.Entities.CRM;

public class Opportunity : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public OpportunityStage Stage { get; set; } = OpportunityStage.New;
    public decimal? ExpectedValue { get; set; }
    public DateOnly? ExpectedCloseDate { get; set; }
    public string? Description { get; set; }
    public string? LostReason { get; set; }

    public Guid? LeadId { get; set; }
    public Lead? Lead { get; set; }

    public Guid? ClientId { get; set; }
    public Client? Client { get; set; }

    public Guid? OwnerId { get; set; }
    public Employee? Owner { get; set; }
}