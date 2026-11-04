using ERP.Domain.Common;
using ERP.Domain.Entities.Organization;
using ERP.Domain.Enums;
using TaskStatus = ERP.Domain.Enums.TaskStatus;

namespace ERP.Domain.Entities.Operations;

public class TaskItem : AuditableEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TaskStatus Status { get; set; } = TaskStatus.ToDo;
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public DateTime? DueAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public Guid AssignmentId { get; set; }
    public Assignment Assignment { get; set; } = null!;

    public Guid? AssigneeId { get; set; }
    public Employee? Assignee { get; set; }

    public ICollection<Timesheet> Timesheets { get; set; } = new List<Timesheet>();

    public ICollection<TaskStatusHistory> StatusHistory { get; set; }
    = new List<TaskStatusHistory>();
}