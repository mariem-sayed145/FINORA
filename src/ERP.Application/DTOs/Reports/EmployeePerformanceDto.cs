namespace ERP.Application.DTOs.Reports;

/// <summary>Task and approved-timesheet performance for one employee and period.</summary>
public sealed class EmployeePerformanceDto
{
    /// <summary>Identifier of the employee whose data was summarized.</summary>
    public Guid EmployeeId { get; init; }

    /// <summary>Number of tasks completed during the period.</summary>
    public int CompletedTasks { get; init; }

    /// <summary>Percentage of completed tasks finished on time; null when there are no completed tasks.</summary>
    public decimal? OnTimeRate { get; init; }

    /// <summary>Number of overdue tasks in the report period.</summary>
    public int OverdueTasks { get; init; }

    /// <summary>Approved timesheet hours logged during the period.</summary>
    public decimal LoggedHours { get; init; }
}
