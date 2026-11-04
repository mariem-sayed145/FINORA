using ERP.Domain.Common;
using ERP.Domain.Entities.Organization;
using TaskStatus = ERP.Domain.Enums.TaskStatus;

namespace ERP.Domain.Entities.Operations;

public class TaskStatusHistory : Entity
{
    public Guid TaskItemId { get; set; }
    public TaskItem TaskItem { get; set; } = null!;

    public TaskStatus? PreviousStatus { get; set; }
    public TaskStatus NewStatus { get; set; }

    public Guid? ChangedByEmployeeId { get; set; }
    public Employee? ChangedByEmployee { get; set; }

    public DateTime ChangedAt { get; set; }

    public string? Comment { get; set; }
}