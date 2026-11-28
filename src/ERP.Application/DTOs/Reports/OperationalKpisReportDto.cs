namespace ERP.Application.DTOs.Reports;

public sealed class OperationalKpisReportDto
{
    public int ActiveAssignments { get; init; }

    /// <summary>Completed tasks / tasks due in the period, as a percentage. Null when no task is due.</summary>
    public decimal? TaskCompletionRate { get; init; }

    /// <summary>Tasks completed on or before their due date / completed tasks, as a percentage. Null when none completed.</summary>
    public decimal? OnTimeDeliveryRate { get; init; }

    public int OverdueTasks { get; init; }

    public IReadOnlyList<ReportWorkloadItemDto> Workload { get; init; } = [];

    /// <summary>Names of values returned as null because they cannot be calculated.</summary>
    public IReadOnlyList<string> Unavailable { get; init; } = [];

    public ReportMetaDto Meta { get; init; } = new();
}

public sealed class ReportWorkloadItemDto
{
    public Guid EmployeeId { get; init; }
    public string Name { get; init; } = string.Empty;
    public int OpenTasks { get; init; }
    public int OverdueTasks { get; init; }
}
