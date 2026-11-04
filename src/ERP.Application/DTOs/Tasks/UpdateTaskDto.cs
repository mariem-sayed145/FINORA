using ERP.Domain.Enums;

namespace ERP.Application.DTOs.Operations.Tasks;

public sealed class UpdateTaskDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public TaskPriority Priority { get; set; }

    public DateOnly Deadline { get; set; }

    public string Version { get; set; } = string.Empty;
}