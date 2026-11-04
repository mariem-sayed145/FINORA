namespace ERP.Application.DTOs.Operations.Tasks;

public sealed class TaskDto
{
    public Guid Id { get; set; }
    public Guid AssignmentId { get; set; }
    public string AssignmentName { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;

    public DateOnly? Deadline { get; set; }

    public Guid? AssigneeEmployeeId { get; set; }
    public string? AssigneeName { get; set; }

    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public string Version { get; set; } = string.Empty;
}