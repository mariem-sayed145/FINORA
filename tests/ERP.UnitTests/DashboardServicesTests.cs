using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.DTOs.Dashboards;
using ERP.Application.Repositories.Dashboards;
using ERP.Application.Services.Implementations.Dashboards;
using ERP.Domain.Enums;
using TaskStatus = ERP.Domain.Enums.TaskStatus;

namespace ERP.UnitTests;

public class DashboardServicesTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 7, 9, 30, 0, TimeSpan.Zero);

    [Fact]
    public async Task Defaults_to_year_to_date_when_no_period_is_given()
    {
        var result = await CreateService(new FakeRepository()).GetManagementDashboardAsync(new());

        Assert.True(result.IsSuccess);
        Assert.Equal(new DateOnly(2026, 1, 1), result.Data!.Period.From);
        Assert.Equal(new DateOnly(2026, 10, 7), result.Data.Period.To);
        Assert.Equal(Now.UtcDateTime, result.Data.DataAsOf);
    }

    [Fact]
    public async Task Rejects_a_period_where_from_is_after_to()
    {
        var result = await CreateService(new FakeRepository()).GetManagementDashboardAsync(
            new GetManagementDashboardQueryDto { From = new DateOnly(2026, 5, 1), To = new DateOnly(2026, 4, 1) });

        Assert.False(result.IsSuccess);
        Assert.Equal(DashboardErrors.InvalidPeriod, result.Error);
    }

    [Fact]
    public async Task Rejects_a_period_longer_than_five_years()
    {
        var result = await CreateService(new FakeRepository()).GetManagementDashboardAsync(
            new GetManagementDashboardQueryDto { From = new DateOnly(2018, 1, 1), To = new DateOnly(2026, 1, 1) });

        Assert.Equal(DashboardErrors.PeriodTooLong, result.Error);
    }

    [Fact]
    public async Task Builds_trend_with_zero_months_and_totals_that_match_the_trend()
    {
        var repository = new FakeRepository
        {
            Monthly =
            [
                // Revenue is credit-normal, expenses are debit-normal.
                new LedgerMonthlyTotal(2026, 1, "Revenue", 0m, 1000m),
                new LedgerMonthlyTotal(2026, 1, "Expense", 400m, 0m),
                new LedgerMonthlyTotal(2026, 3, "Revenue", 100m, 600m)
            ]
        };

        var result = await CreateService(repository).GetManagementDashboardAsync(
            new GetManagementDashboardQueryDto { From = new DateOnly(2026, 1, 15), To = new DateOnly(2026, 3, 10) });

        var dashboard = result.Data!;
        Assert.Equal(new[] { "2026-01", "2026-02", "2026-03" }, dashboard.Trend.Select(point => point.Period).ToArray());
        Assert.Equal(600m, dashboard.Trend[0].Profit);
        Assert.Equal(0m, dashboard.Trend[1].Profit);
        Assert.Equal(500m, dashboard.Trend[2].Revenue);
        Assert.Equal(1500m, dashboard.Revenue);
        Assert.Equal(400m, dashboard.Expenses);
        Assert.Equal(1100m, dashboard.NetProfit);
    }

    [Fact]
    public async Task Returns_null_rates_and_marks_them_unavailable_when_there_is_no_data()
    {
        var result = await CreateService(new FakeRepository()).GetManagementDashboardAsync(new());

        var dashboard = result.Data!;
        Assert.Null(dashboard.OperationalKpis.TaskCompletionRate);
        Assert.Null(dashboard.OperationalKpis.OnTimeDeliveryRate);
        Assert.Contains("operationalKpis.taskCompletionRate", dashboard.Unavailable);
        Assert.Contains("operationalKpis.onTimeDeliveryRate", dashboard.Unavailable);
        Assert.Empty(dashboard.LatestAiInsights);
    }

    [Fact]
    public async Task Calculates_operational_rates_as_percentages()
    {
        var repository = new FakeRepository
        {
            Operational = new OperationalSnapshot(
                ActiveAssignments: 4,
                TasksDueInPeriod: 8,
                CompletedTasksDueInPeriod: 6,
                CompletedOnTimeTasksDueInPeriod: 5,
                OverdueTasks: 2)
        };

        var result = await CreateService(repository).GetManagementDashboardAsync(new());

        var kpis = result.Data!.OperationalKpis;
        Assert.Equal(4, kpis.ActiveAssignments);
        Assert.Equal(75.0m, kpis.TaskCompletionRate);
        Assert.Equal(83.3m, kpis.OnTimeDeliveryRate);
        Assert.Equal(2, kpis.OverdueTasks);
        Assert.Empty(result.Data.Unavailable);
    }

    [Fact]
    public async Task Finance_lists_every_invoice_status_even_when_there_are_none()
    {
        var repository = new FakeRepository
        {
            StatusCounts = [new InvoiceStatusCount(ERP.Domain.Enums.InvoiceStatus.Issued, 3)]
        };

        var result = await CreateService(repository).GetFinanceDashboardAsync(new());

        var byStatus = result.Data!.InvoicesByStatus;
        Assert.Equal(Enum.GetValues<ERP.Domain.Enums.InvoiceStatus>().Length, byStatus.Count);
        Assert.Equal(3, byStatus["Issued"]);
        Assert.Equal(0, byStatus["Draft"]);
    }

    [Fact]
    public async Task Finance_rejects_an_invalid_period()
    {
        var result = await CreateService(new FakeRepository()).GetFinanceDashboardAsync(
            new GetFinanceDashboardQueryDto { From = new DateOnly(2026, 5, 1), To = new DateOnly(2026, 4, 1) });

        Assert.Equal(DashboardErrors.InvalidPeriod, result.Error);
    }

    [Fact]
    public async Task Finance_calculates_days_overdue_and_trial_balance_flag()
    {
        var repository = new FakeRepository
        {
            Overdue =
            [
                new OverdueInvoiceRow(Guid.NewGuid(), "INV-1", "Acme", new DateOnly(2026, 10, 1), 250m)
            ],
            Trial = new TrialBalanceTotals(500m, 400m)
        };

        var result = await CreateService(repository).GetFinanceDashboardAsync(new());

        Assert.Equal(6, result.Data!.OverdueInvoices[0].DaysOverdue);
        Assert.False(result.Data.TrialBalanceStatus.IsBalanced);
        Assert.Equal(new DateOnly(2026, 10, 7), result.Data.TrialBalanceStatus.AsOfDate);
    }

    [Fact]
    public async Task Manager_dashboard_requires_an_employee_id()
    {
        var result = await CreateService(new FakeRepository()).GetManagerDashboardAsync(new());

        Assert.Equal(DashboardErrors.EmployeeRequired, result.Error);
    }

    [Fact]
    public async Task Manager_dashboard_rejects_an_unknown_employee()
    {
        var result = await CreateService(new FakeRepository { EmployeeExists = false })
            .GetManagerDashboardAsync(new GetManagerDashboardQueryDto { EmployeeId = Guid.NewGuid() });

        Assert.Equal(DashboardErrors.EmployeeNotFound, result.Error);
    }

    [Fact]
    public async Task Manager_dashboard_calculates_progress_and_lists_every_task_status()
    {
        var repository = new FakeRepository
        {
            ManagerAssignments =
            [
                new ManagerAssignmentRow(Guid.NewGuid(), "With tasks", AssignmentStatus.InProgress, 6, 3),
                new ManagerAssignmentRow(Guid.NewGuid(), "No tasks", AssignmentStatus.Planned, 0, 0)
            ],
            ManagerStatusCounts = [new TaskStatusCount(TaskStatus.Blocked, 2)]
        };

        var result = await CreateService(repository)
            .GetManagerDashboardAsync(new GetManagerDashboardQueryDto { EmployeeId = Guid.NewGuid() });

        var dashboard = result.Data!;
        Assert.Equal(50.0m, dashboard.Assignments[0].Progress);
        Assert.Null(dashboard.Assignments[1].Progress);
        Assert.Equal(Enum.GetValues<TaskStatus>().Length, dashboard.TeamTasksByStatus.Count);
        Assert.Equal(2, dashboard.TeamTasksByStatus["Blocked"]);
        Assert.Equal(0, dashboard.TeamTasksByStatus["ToDo"]);
    }

    [Fact]
    public async Task Employee_dashboard_requires_an_employee_id()
    {
        var result = await CreateService(new FakeRepository()).GetEmployeeDashboardAsync(new());

        Assert.Equal(DashboardErrors.EmployeeRequired, result.Error);
    }

    [Fact]
    public async Task Employee_dashboard_marks_overdue_tasks_and_keeps_only_future_deadlines()
    {
        var repository = new FakeRepository
        {
            EmployeeTasks =
            [
                new TaskRow(Guid.NewGuid(), "Late", Guid.NewGuid(), "A", null, TaskStatus.InProgress, TaskPriority.High, new DateTime(2026, 10, 1)),
                new TaskRow(Guid.NewGuid(), "Soon", Guid.NewGuid(), "A", null, TaskStatus.ToDo, TaskPriority.Low, new DateTime(2026, 10, 20)),
                new TaskRow(Guid.NewGuid(), "No date", Guid.NewGuid(), "A", null, TaskStatus.ToDo, TaskPriority.Low, null)
            ]
        };

        var result = await CreateService(repository)
            .GetEmployeeDashboardAsync(new GetEmployeeDashboardQueryDto { EmployeeId = Guid.NewGuid() });

        var dashboard = result.Data!;
        Assert.True(dashboard.MyTasks[0].IsOverdue);
        Assert.False(dashboard.MyTasks[1].IsOverdue);
        Assert.False(dashboard.MyTasks[2].IsOverdue);
        Assert.Single(dashboard.Deadlines);
        Assert.Equal("Soon", dashboard.Deadlines[0].Title);
    }

    private static DashboardServices CreateService(FakeRepository repository)
        => new(repository, new FixedTimeProvider(Now), new TestAdminUser());

    private sealed class TestAdminUser : ICurrentUser
    {
        public Guid? UserId => Guid.Parse("11111111-1111-1111-1111-111111111111");
        public Guid? EmployeeId => null;
        public string? Email => "admin@finora.local";
        public IReadOnlyList<string> Roles => [RoleConstants.Admin];
        public IReadOnlyList<string> Permissions => PermissionConstants.All;
        public bool IsAuthenticated => true;
        public bool MustChangePassword => false;
        public bool HasPermission(string permission) => true;
        public bool IsInRole(string role) => string.Equals(role, RoleConstants.Admin, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeRepository : IDashboardRepository
    {
        public IReadOnlyList<LedgerMonthlyTotal> Monthly { get; init; } = [];
        public decimal Cash { get; init; }
        public ReceivablesSnapshot Receivables { get; init; } = new(0m, 0m);
        public OperationalSnapshot Operational { get; init; } = new(0, 0, 0, 0, 0);
        public IReadOnlyList<InvoiceStatusCount> StatusCounts { get; init; } = [];
        public IReadOnlyList<OverdueInvoiceRow> Overdue { get; init; } = [];
        public IReadOnlyList<RecentPaymentRow> Payments { get; init; } = [];
        public ExpenseSummarySnapshot Expenses { get; init; } = new(0, 0m, []);
        public TrialBalanceTotals Trial { get; init; } = new(0m, 0m);
        public bool EmployeeExists { get; init; } = true;
        public IReadOnlyList<ManagerAssignmentRow> ManagerAssignments { get; init; } = [];
        public IReadOnlyList<TaskStatusCount> ManagerStatusCounts { get; init; } = [];
        public IReadOnlyList<TaskRow> ManagerDeadlines { get; init; } = [];
        public IReadOnlyList<WorkloadRow> ManagerWorkload { get; init; } = [];
        public IReadOnlyList<TaskRow> EmployeeTasks { get; init; } = [];
        public IReadOnlyList<TaskStatusCount> EmployeeStatusCounts { get; init; } = [];
        public IReadOnlyList<NotificationRow> Notifications { get; init; } = [];

        public Task<bool> EmployeeExistsAsync(Guid employeeId, CancellationToken cancellationToken = default)
            => Task.FromResult(EmployeeExists);

        public Task<IReadOnlyList<ManagerAssignmentRow>> GetManagerAssignmentsAsync(
            Guid managerId, CancellationToken cancellationToken = default)
            => Task.FromResult(ManagerAssignments);

        public Task<IReadOnlyList<TaskStatusCount>> GetManagerTaskStatusCountsAsync(
            Guid managerId, CancellationToken cancellationToken = default)
            => Task.FromResult(ManagerStatusCounts);

        public Task<IReadOnlyList<TaskRow>> GetManagerUpcomingDeadlinesAsync(
            Guid managerId, DateTime nowUtc, int take, CancellationToken cancellationToken = default)
            => Task.FromResult(ManagerDeadlines);

        public Task<IReadOnlyList<WorkloadRow>> GetManagerWorkloadAsync(
            Guid managerId, DateTime nowUtc, CancellationToken cancellationToken = default)
            => Task.FromResult(ManagerWorkload);

        public Task<IReadOnlyList<TaskRow>> GetEmployeeOpenTasksAsync(
            Guid employeeId, int take, CancellationToken cancellationToken = default)
            => Task.FromResult(EmployeeTasks);

        public Task<IReadOnlyList<TaskStatusCount>> GetEmployeeTaskStatusCountsAsync(
            Guid employeeId, CancellationToken cancellationToken = default)
            => Task.FromResult(EmployeeStatusCounts);

        public Task<IReadOnlyList<NotificationRow>> GetRecentNotificationsAsync(
            Guid userId, int take, CancellationToken cancellationToken = default)
            => Task.FromResult(Notifications);

        public Task<IReadOnlyList<InvoiceStatusCount>> GetInvoiceStatusCountsAsync(
            DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
            => Task.FromResult(StatusCounts);

        public Task<IReadOnlyList<OverdueInvoiceRow>> GetOverdueInvoicesAsync(
            DateOnly asOf, int take, CancellationToken cancellationToken = default)
            => Task.FromResult(Overdue);

        public Task<IReadOnlyList<RecentPaymentRow>> GetRecentPaymentsAsync(
            DateOnly from, DateOnly to, int take, CancellationToken cancellationToken = default)
            => Task.FromResult(Payments);

        public Task<ExpenseSummarySnapshot> GetExpenseSummaryAsync(
            DateOnly from, DateOnly to, int topCategories, CancellationToken cancellationToken = default)
            => Task.FromResult(Expenses);

        public Task<TrialBalanceTotals> GetTrialBalanceTotalsAsync(
            DateOnly asOf, CancellationToken cancellationToken = default)
            => Task.FromResult(Trial);

        public Task<IReadOnlyList<LedgerMonthlyTotal>> GetMonthlyProfitAndLossAsync(
            DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
            => Task.FromResult(Monthly);

        public Task<decimal> GetCashBalanceAsync(DateOnly asOf, CancellationToken cancellationToken = default)
            => Task.FromResult(Cash);

        public Task<ReceivablesSnapshot> GetReceivablesAsync(DateOnly asOf, CancellationToken cancellationToken = default)
            => Task.FromResult(Receivables);

        public Task<OperationalSnapshot> GetOperationalSnapshotAsync(
            DateOnly from, DateOnly to, DateTime nowUtc, CancellationToken cancellationToken = default)
            => Task.FromResult(Operational);
    }
}
