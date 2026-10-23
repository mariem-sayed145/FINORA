using ERP.Domain.Common;
using ERP.Domain.Entities.Operations;

namespace ERP.Domain.Entities.Organization;

public class Employee : AuditableEntity , ISoftDeletable
{

    public string EmployeeNumber { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? JobTitle { get; set; }
    public DateOnly HireDate { get; set; }
    public bool IsActive { get; set; } = true;
    
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
    
    public Guid DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    public Guid? ManagerId { get; set; }
    public Employee? Manager { get; set; }
    public ICollection<Employee> DirectReports { get; set; } = new List<Employee>();

    public ICollection<TaskItem> AssignedTasks { get; set; } = new List<TaskItem>();
    public ICollection<Timesheet> Timesheets { get; set; } = new List<Timesheet>();
}