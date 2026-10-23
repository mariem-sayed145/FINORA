using ERP.Domain.Common;

namespace ERP.Domain.Entities.Services;

public class Service : AuditableEntity , ISoftDeletable
{
    
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Category { get; set; }
    public bool IsActive { get; set; } = true;
    
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
    
    public ICollection<ContractService> ContractServices { get; set; }
        = new List<ContractService>();

}