namespace ERP.Application.DTOs.Dashboards;

public sealed class ManagementDashboardDto
{
    public DashboardPeriodDto Period { get; init; } = new();

    public decimal Revenue { get; init; }

    public decimal Expenses { get; init; }

    public decimal NetProfit { get; init; }

    public IReadOnlyList<DashboardTrendPointDto> Trend { get; init; } = [];

    public decimal OutstandingReceivables { get; init; }

    public decimal OverdueAmount { get; init; }

    public decimal CashPosition { get; init; }

    public OperationalKpisDto OperationalKpis { get; init; } = new();

    /// <summary>
    /// Always empty for now: AI results are not persisted yet (SRS-AI-010 is TBD).
    /// </summary>
    public IReadOnlyList<AiInsightSummaryDto> LatestAiInsights { get; init; } = [];

    /// <summary>
    /// Names of values that could not be computed. Those values are returned as null and never fabricated.
    /// </summary>
    public IReadOnlyList<string> Unavailable { get; init; } = [];

    public DateTime DataAsOf { get; init; }
}

public sealed class DashboardPeriodDto
{
    public DateOnly From { get; init; }

    public DateOnly To { get; init; }
}

public sealed class DashboardTrendPointDto
{
    /// <summary>Month in the form yyyy-MM.</summary>
    public string Period { get; init; } = string.Empty;

    public decimal Revenue { get; init; }

    public decimal Expenses { get; init; }

    public decimal Profit { get; init; }
}

public sealed class OperationalKpisDto
{
    public int ActiveAssignments { get; init; }

    /// <summary>Percentage (0-100) of tasks due in the period that are completed. Null when no task is due.</summary>
    public decimal? TaskCompletionRate { get; init; }

    /// <summary>Percentage (0-100) of completed tasks that finished on or before their due date. Null when none completed.</summary>
    public decimal? OnTimeDeliveryRate { get; init; }

    public int OverdueTasks { get; init; }
}

public sealed class AiInsightSummaryDto
{
    public Guid Id { get; init; }

    public string Summary { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }
}
