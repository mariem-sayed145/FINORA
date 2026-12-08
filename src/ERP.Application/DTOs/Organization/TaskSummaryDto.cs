namespace ERP.Application.DTOs.Organization;

/// <summary>Summary of an open task assigned to an employee.</summary>
public sealed class TaskSummaryDto
{
    public Guid TaskId { get; init; }
    public string Title { get; init; } = string.Empty;
    public Guid AssignmentId { get; init; }
    public string AssignmentName { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string Priority { get; init; } = string.Empty;
    public DateOnly? Deadline { get; init; }
}
