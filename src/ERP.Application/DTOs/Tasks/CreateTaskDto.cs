using ERP.Domain.Enums;

namespace ERP.Application.DTOs.Operations.Tasks;

public sealed class CreateTaskDto
{
    public Guid AssignmentId { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    public DateOnly Deadline { get; set; }
}