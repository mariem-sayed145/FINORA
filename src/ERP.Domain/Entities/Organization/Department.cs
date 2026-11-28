using ERP.Domain.Common;

namespace ERP.Domain.Entities.Organization;

public class Department : AuditableEntity
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public Guid? ParentDepartmentId { get; set; }
    public Department? ParentDepartment { get; set; }
    
    public ICollection<Department> SubDepartments { get; set; }
        = new List<Department>();

    public ICollection<Employee> Employees { get; set; }
        = new List<Employee>();
}