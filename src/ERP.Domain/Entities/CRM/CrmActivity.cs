using ERP.Domain.Common;

namespace ERP.Domain.Entities.CRM;

public class CrmActivity : AuditableEntity
{
    public string ActivityType { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime ActivityDate { get; set; }
    public DateTime? DueDate { get; set; }

    public Guid? LeadId { get; set; }
    public Lead? Lead { get; set; }

    public Guid? OpportunityId { get; set; }
    public Opportunity? Opportunity { get; set; }

    public Guid? ClientId { get; set; }
    public Client? Client { get; set; }

    public Guid? EmployeeId { get; set; }
}