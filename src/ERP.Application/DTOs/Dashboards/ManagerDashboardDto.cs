namespace ERP.Application.DTOs.Dashboards;

public sealed class ManagerDashboardDto
{
    /// <summary>Assignments managed by the caller (cancelled ones are left out).</summary>
    public IReadOnlyList<ManagerAssignmentDto> Assignments { get; init; } = [];

    /// <summary>Tasks of those assignments per status. Every status is always present, with 0 when empty.</summary>
    public IReadOnlyDictionary<string, int> TeamTasksByStatus { get; init; } = new Dictionary<string, int>();

    /// <summary>Next open tasks that are due, soonest first (at most 10).</summary>
    public IReadOnlyList<DeadlineTaskDto> UpcomingDeadlines { get; init; } = [];

    /// <summary>Open tasks per employee across the managed assignments.</summary>
    public IReadOnlyList<DashboardEmployeeWorkloadDto> WorkloadPerEmployee { get; init; } = [];

    public DateTime DataAsOf { get; init; }
}

public sealed class ManagerAssignmentDto
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;

    /// <summary>Percentage of non-cancelled tasks that are completed. Null when the assignment has no tasks.</summary>
    public decimal? Progress { get; init; }
}

public sealed class DeadlineTaskDto
{
    public Guid TaskId { get; init; }
    public string Title { get; init; } = string.Empty;
    public Guid AssignmentId { get; init; }
    public string AssignmentTitle { get; init; } = string.Empty;
    public string? AssigneeName { get; init; }
    public string Status { get; init; } = string.Empty;
    public string Priority { get; init; } = string.Empty;
    public DateTime DueAt { get; init; }
}

public sealed class DashboardEmployeeWorkloadDto
{
    public Guid EmployeeId { get; init; }
    public string Name { get; init; } = string.Empty;
    public int OpenTasks { get; init; }
    public int OverdueTasks { get; init; }
}
