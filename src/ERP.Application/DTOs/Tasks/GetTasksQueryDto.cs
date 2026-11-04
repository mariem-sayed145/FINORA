using ERP.Domain.Enums;
using TaskStatus = ERP.Domain.Enums.TaskStatus;

namespace ERP.Application.DTOs.Operations.Tasks;

public sealed class GetTasksQueryDto
{
    public Guid? AssignmentId { get; set; }
    public Guid? AssigneeEmployeeId { get; set; }

    public TaskStatus? Status { get; set; }
    public TaskPriority? Priority { get; set; }

    public DateOnly? DeadlineFrom { get; set; }
    public DateOnly? DeadlineTo { get; set; }

    public bool? Overdue { get; set; }

    public string? Search { get; set; }

    public string SortBy { get; set; } = "createdAt";
    public bool Descending { get; set; } = true;

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

    public const int MaximumPageSize = 100;
}