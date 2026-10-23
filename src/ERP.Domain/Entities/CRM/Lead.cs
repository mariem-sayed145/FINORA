using ERP.Domain.Common;
using ERP.Domain.Entities.Organization;
using ERP.Domain.Enums;

namespace ERP.Domain.Entities.CRM;

public class Lead : AuditableEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? CompanyName { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Source { get; set; }
    public LeadStatus Status { get; set; } = LeadStatus.New;
    public string? Notes { get; set; }

    public Guid? OwnerId { get; set; }
    public Employee? Owner { get; set; }

    public ICollection<Opportunity> Opportunities { get; set; } = new List<Opportunity>();
}