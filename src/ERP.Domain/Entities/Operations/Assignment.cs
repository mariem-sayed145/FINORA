using ERP.Domain.Common;
using ERP.Domain.Entities.Organization;
using ERP.Domain.Entities.Services;
using ERP.Domain.Enums;

namespace ERP.Domain.Entities.Operations;

public class Assignment : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public AssignmentStatus Status { get; set; } = AssignmentStatus.Planned;
    public string? Description { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? DueDate { get; set; }

    public Guid ContractId { get; set; }
    public Contract Contract { get; set; } = null!;

    public Guid? ContractServiceId { get; set; }
    public ContractService? ContractService { get; set; }

    public Guid? ManagerId { get; set; }
    public Employee? Manager { get; set; }

    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
}
