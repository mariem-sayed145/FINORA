using ERP.Domain.Common;
using ERP.Domain.Entities.Organization;
using ERP.Domain.Entities.Services;

namespace ERP.Domain.Entities.CRM;

public class Client : AuditableEntity , ISoftDeletable
{
    public string Name { get; set; } = string.Empty;
    public string? LegalName { get; set; }
    public string? TaxNumber { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public string? Industry { get; set; }
    public bool IsActive { get; set; } = true;
    public Guid? OriginOpportunityId { get; set; }
    public Guid? OwnerId { get; set; }
    public Employee? Owner { get; set; }
    
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
    
    public ICollection<Contract> Contracts { get; set; } = new List<Contract>();
    public ICollection<Opportunity> Opportunities { get; set; } = new List<Opportunity>();
}
