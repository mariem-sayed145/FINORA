using ERP.Domain.Enums;

namespace ERP.Application.Repositories.Organization;

/// <summary>Read model for an open task included in E033.</summary>
public sealed record EmployeeOpenTaskRow(
    Guid TaskId, string Title, Guid AssignmentId, string AssignmentName,
    ERP.Domain.Enums.TaskStatus Status, TaskPriority Priority, DateTime? DueAt);
