namespace ERP.Application.DTOs.Dashboards;

public sealed class EmployeeDashboardDto
{
    /// <summary>The employee's open tasks, soonest due first (at most 50).</summary>
    public IReadOnlyList<MyTaskDto> MyTasks { get; init; } = [];

    /// <summary>All of the employee's tasks per status. Every status is always present, with 0 when empty.</summary>
    public IReadOnlyDictionary<string, int> TaskCountsByStatus { get; init; } = new Dictionary<string, int>();

    /// <summary>Next open tasks that are due, soonest first (at most 10).</summary>
    public IReadOnlyList<DeadlineTaskDto> Deadlines { get; init; } = [];

    /// <summary>Latest notifications received by the employee (at most 10).</summary>
    public IReadOnlyList<RecentNotificationDto> RecentNotifications { get; init; } = [];

    public DateTime DataAsOf { get; init; }
}

public sealed class MyTaskDto
{
    public Guid TaskId { get; init; }
    public string Title { get; init; } = string.Empty;
    public Guid AssignmentId { get; init; }
    public string AssignmentTitle { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string Priority { get; init; } = string.Empty;
    public DateTime? DueAt { get; init; }
    public bool IsOverdue { get; init; }
}

public sealed class RecentNotificationDto
{
    public Guid Id { get; init; }
    public string Type { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public bool IsRead { get; init; }
    public DateTime CreatedAt { get; init; }
}
