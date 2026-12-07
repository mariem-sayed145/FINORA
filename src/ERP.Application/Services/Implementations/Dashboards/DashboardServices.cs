using ERP.Application.Abstractions.Identity;
using ERP.Application.Common;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Dashboards;
using ERP.Application.Repositories.Dashboards;
using ERP.Application.Services.Interfaces.Dashboards;
using ERP.Domain.Enums;
using TaskStatus = ERP.Domain.Enums.TaskStatus;

namespace ERP.Application.Services.Implementations.Dashboards;

public class DashboardServices : IDashboardServices
{
    private const int MaximumPeriodDays = 366 * 5;
    private const int ListSize = 10;
    private const int TopCategoriesCount = 5;
    private const int MyTasksSize = 50;

    private readonly IDashboardRepository _repository;
    private readonly TimeProvider _timeProvider;
    private readonly ICurrentUser? _currentUser;

    public DashboardServices(
        IDashboardRepository repository,
        TimeProvider timeProvider,
        ICurrentUser? currentUser = null)
    {
        _repository = repository;
        _timeProvider = timeProvider;
        _currentUser = currentUser;
    }

    public async Task<GenericResult<ManagementDashboardDto>> GetManagementDashboardAsync(
        GetManagementDashboardQueryDto query,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser is null ||
            !_currentUser.IsAuthenticated ||
            !(_currentUser.IsInRole(RoleConstants.Admin) || _currentUser.IsInRole(RoleConstants.Management)))
        {
            return GenericResult<ManagementDashboardDto>.Failure(DashboardErrors.Forbidden);
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(nowUtc);

        var (from, to, periodError) = ResolvePeriod(query.From, query.To, today);
        if (periodError is not null)
            return GenericResult<ManagementDashboardDto>.Failure(periodError);

        // Queries run one after another: they share a single scoped DbContext.
        var monthlyTotals = await _repository.GetMonthlyProfitAndLossAsync(from, to, cancellationToken);
        var cashPosition = await _repository.GetCashBalanceAsync(to, cancellationToken);
        var receivables = await _repository.GetReceivablesAsync(today, cancellationToken);
        var operational = await _repository.GetOperationalSnapshotAsync(from, to, nowUtc, cancellationToken);

        var trend = BuildTrend(from, to, monthlyTotals);
        var revenue = trend.Sum(point => point.Revenue);
        var expenses = trend.Sum(point => point.Expenses);

        var unavailable = new List<string>();
        var completionRate = ToPercentage(operational.CompletedTasksDueInPeriod, operational.TasksDueInPeriod);
        var onTimeRate = ToPercentage(operational.CompletedOnTimeTasksDueInPeriod, operational.CompletedTasksDueInPeriod);

        if (completionRate is null)
            unavailable.Add("operationalKpis.taskCompletionRate");

        if (onTimeRate is null)
            unavailable.Add("operationalKpis.onTimeDeliveryRate");

        var dashboard = new ManagementDashboardDto
        {
            Period = new DashboardPeriodDto { From = from, To = to },
            Revenue = revenue,
            Expenses = expenses,
            NetProfit = revenue - expenses,
            Trend = trend,
            OutstandingReceivables = receivables.Outstanding,
            OverdueAmount = receivables.Overdue,
            CashPosition = cashPosition,
            OperationalKpis = new OperationalKpisDto
            {
                ActiveAssignments = operational.ActiveAssignments,
                TaskCompletionRate = completionRate,
                OnTimeDeliveryRate = onTimeRate,
                OverdueTasks = operational.OverdueTasks
            },
            LatestAiInsights = [],
            Unavailable = unavailable,
            DataAsOf = nowUtc
        };

        return GenericResult<ManagementDashboardDto>.Success(dashboard);
    }

    public async Task<GenericResult<ManagerDashboardDto>> GetManagerDashboardAsync(
        GetManagerDashboardQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var (resolvedEmployeeId, scopeError) = ResolveScopedEmployeeId(query.EmployeeId);
        if (scopeError is not null)
            return GenericResult<ManagerDashboardDto>.Failure(scopeError);

        var employeeError = await ValidateEmployeeAsync(resolvedEmployeeId, cancellationToken);
        if (employeeError is not null)
            return GenericResult<ManagerDashboardDto>.Failure(employeeError);

        var managerId = resolvedEmployeeId!.Value;
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        // Queries run one after another: they share a single scoped DbContext.
        var assignments = await _repository.GetManagerAssignmentsAsync(managerId, cancellationToken);
        var statusCounts = await _repository.GetManagerTaskStatusCountsAsync(managerId, cancellationToken);
        var deadlines = await _repository.GetManagerUpcomingDeadlinesAsync(managerId, nowUtc, ListSize, cancellationToken);
        var workload = await _repository.GetManagerWorkloadAsync(managerId, nowUtc, cancellationToken);

        var dashboard = new ManagerDashboardDto
        {
            Assignments = assignments
                .Select(row => new ManagerAssignmentDto
                {
                    Id = row.Id,
                    Title = row.Name,
                    Status = row.Status.ToString(),
                    Progress = row.TotalTasks == 0
                        ? null
                        : Math.Round(row.CompletedTasks * 100m / row.TotalTasks, 1)
                })
                .ToList(),
            TeamTasksByStatus = ToStatusDictionary(statusCounts),
            UpcomingDeadlines = deadlines.Select(ToDeadlineDto).ToList(),
            WorkloadPerEmployee = workload
                .Select(row => new DashboardEmployeeWorkloadDto
                {
                    EmployeeId = row.EmployeeId,
                    Name = row.Name,
                    OpenTasks = row.OpenTasks,
                    OverdueTasks = row.OverdueTasks
                })
                .ToList(),
            DataAsOf = nowUtc
        };

        return GenericResult<ManagerDashboardDto>.Success(dashboard);
    }

    public async Task<GenericResult<EmployeeDashboardDto>> GetEmployeeDashboardAsync(
        GetEmployeeDashboardQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var (resolvedEmployeeId, scopeError) = ResolveScopedEmployeeId(query.EmployeeId);
        if (scopeError is not null)
            return GenericResult<EmployeeDashboardDto>.Failure(scopeError);

        var employeeError = await ValidateEmployeeAsync(resolvedEmployeeId, cancellationToken);
        if (employeeError is not null)
            return GenericResult<EmployeeDashboardDto>.Failure(employeeError);

        var employeeId = resolvedEmployeeId!.Value;
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var openTasks = await _repository.GetEmployeeOpenTasksAsync(employeeId, MyTasksSize, cancellationToken);
        var statusCounts = await _repository.GetEmployeeTaskStatusCountsAsync(employeeId, cancellationToken);
        var notificationUserId = _currentUser!.UserId ?? employeeId;
        var notifications = await _repository.GetRecentNotificationsAsync(notificationUserId, ListSize, cancellationToken);

        var dashboard = new EmployeeDashboardDto
        {
            MyTasks = openTasks
                .Select(row => new MyTaskDto
                {
                    TaskId = row.TaskId,
                    Title = row.Title,
                    AssignmentId = row.AssignmentId,
                    AssignmentTitle = row.AssignmentName,
                    Status = row.Status.ToString(),
                    Priority = row.Priority.ToString(),
                    DueAt = row.DueAt,
                    IsOverdue = row.DueAt is not null && row.DueAt < nowUtc
                })
                .ToList(),
            TaskCountsByStatus = ToStatusDictionary(statusCounts),
            Deadlines = openTasks
                .Where(row => row.DueAt is not null && row.DueAt >= nowUtc)
                .OrderBy(row => row.DueAt)
                .Take(ListSize)
                .Select(ToDeadlineDto)
                .ToList(),
            RecentNotifications = notifications
                .Select(row => new RecentNotificationDto
                {
                    Id = row.Id,
                    Type = row.Type,
                    Title = row.Title,
                    Message = row.Message,
                    IsRead = row.IsRead,
                    CreatedAt = row.CreatedAt
                })
                .ToList(),
            DataAsOf = nowUtc
        };

        return GenericResult<EmployeeDashboardDto>.Success(dashboard);
    }

    private (Guid? EmployeeId, string? Error) ResolveScopedEmployeeId(Guid? requestedEmployeeId)
    {
        if (_currentUser is null || !_currentUser.IsAuthenticated)
            return (null, DashboardErrors.Forbidden);

        var isPrivileged = _currentUser.IsInRole(RoleConstants.Admin) ||
                           _currentUser.IsInRole(RoleConstants.Management);
        if (isPrivileged)
            return (requestedEmployeeId ?? _currentUser.EmployeeId, null);

        if (!_currentUser.EmployeeId.HasValue)
            return (null, DashboardErrors.Forbidden);

        if (requestedEmployeeId.HasValue && requestedEmployeeId.Value != _currentUser.EmployeeId.Value)
            return (null, DashboardErrors.Forbidden);

        return (_currentUser.EmployeeId.Value, null);
    }

    private async Task<string?> ValidateEmployeeAsync(Guid? employeeId, CancellationToken cancellationToken)
    {
        if (employeeId is null || employeeId == Guid.Empty)
            return DashboardErrors.EmployeeRequired;

        return await _repository.EmployeeExistsAsync(employeeId.Value, cancellationToken)
            ? null
            : DashboardErrors.EmployeeNotFound;
    }

    /// <summary>Every status is listed, so the client never has to guess a missing key.</summary>
    private static Dictionary<string, int> ToStatusDictionary(IReadOnlyList<TaskStatusCount> counts)
        => Enum.GetValues<TaskStatus>()
            .ToDictionary(
                status => status.ToString(),
                status => counts.Where(item => item.Status == status).Sum(item => item.Count));

    private static DeadlineTaskDto ToDeadlineDto(TaskRow row) => new()
    {
        TaskId = row.TaskId,
        Title = row.Title,
        AssignmentId = row.AssignmentId,
        AssignmentTitle = row.AssignmentName,
        AssigneeName = row.AssigneeName,
        Status = row.Status.ToString(),
        Priority = row.Priority.ToString(),
        DueAt = row.DueAt!.Value
    };

    public async Task<GenericResult<FinanceDashboardDto>> GetFinanceDashboardAsync(
        GetFinanceDashboardQueryDto query,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser is null ||
            !_currentUser.IsAuthenticated ||
            !(_currentUser.IsInRole(RoleConstants.Admin) || _currentUser.IsInRole(RoleConstants.Finance)))
        {
            return GenericResult<FinanceDashboardDto>.Failure(DashboardErrors.Forbidden);
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(nowUtc);

        var (from, to, periodError) = ResolvePeriod(query.From, query.To, today);
        if (periodError is not null)
            return GenericResult<FinanceDashboardDto>.Failure(periodError);

        // Queries run one after another: they share a single scoped DbContext.
        var statusCounts = await _repository.GetInvoiceStatusCountsAsync(from, to, cancellationToken);
        var overdueInvoices = await _repository.GetOverdueInvoicesAsync(today, ListSize, cancellationToken);
        var recentPayments = await _repository.GetRecentPaymentsAsync(from, to, ListSize, cancellationToken);
        var receivables = await _repository.GetReceivablesAsync(today, cancellationToken);
        var monthlyTotals = await _repository.GetMonthlyProfitAndLossAsync(from, to, cancellationToken);
        var expenseSummary = await _repository.GetExpenseSummaryAsync(from, to, TopCategoriesCount, cancellationToken);
        var trialBalance = await _repository.GetTrialBalanceTotalsAsync(to, cancellationToken);

        // Every status is listed, so the client never has to guess a missing key.
        var invoicesByStatus = Enum.GetValues<InvoiceStatus>()
            .ToDictionary(
                status => status.ToString(),
                status => statusCounts.Where(item => item.Status == status).Sum(item => item.Count));

        var ledgerExpenses = monthlyTotals
            .Where(total => total.AccountType == LedgerRules.ExpenseAccountType)
            .Sum(total => total.Debit - total.Credit);

        var dashboard = new FinanceDashboardDto
        {
            Period = new DashboardPeriodDto { From = from, To = to },
            InvoicesByStatus = invoicesByStatus,
            OverdueInvoices = overdueInvoices
                .Select(row => new OverdueInvoiceDto
                {
                    InvoiceId = row.InvoiceId,
                    InvoiceNumber = row.InvoiceNumber,
                    ClientName = row.ClientName,
                    DueDate = row.DueDate,
                    RemainingBalance = row.RemainingBalance,
                    DaysOverdue = today.DayNumber - row.DueDate.DayNumber
                })
                .ToList(),
            RecentPayments = recentPayments
                .Select(row => new RecentPaymentDto
                {
                    PaymentId = row.PaymentId,
                    InvoiceId = row.InvoiceId,
                    InvoiceNumber = row.InvoiceNumber,
                    Amount = row.Amount,
                    PaymentDate = row.PaymentDate,
                    Method = row.Method,
                    Reference = row.Reference
                })
                .ToList(),
            OutstandingBalances = receivables.Outstanding,
            OverdueAmount = receivables.Overdue,
            ExpensesSummary = new ExpensesSummaryDto
            {
                TotalExpenses = ledgerExpenses,
                RecordedCount = expenseSummary.Count,
                RecordedAmount = expenseSummary.Amount,
                TopCategories = expenseSummary.TopCategories
                    .Select(category => new ExpenseCategorySummaryDto
                    {
                        CategoryId = category.CategoryId,
                        Name = category.Name,
                        Amount = category.Amount
                    })
                    .ToList()
            },
            TrialBalanceStatus = new TrialBalanceStatusDto
            {
                IsBalanced = trialBalance.Debit == trialBalance.Credit,
                AsOfDate = to
            },
            FlaggedAnomalies = [],
            DataAsOf = nowUtc
        };

        return GenericResult<FinanceDashboardDto>.Success(dashboard);
    }

    /// <summary>
    /// The default period is TBD in the SRS; year-to-date is used until it is decided.
    /// Returns an error code instead of a period when the range is invalid.
    /// </summary>
    private static (DateOnly From, DateOnly To, string? Error) ResolvePeriod(
        DateOnly? requestedFrom,
        DateOnly? requestedTo,
        DateOnly today)
    {
        var from = requestedFrom ?? new DateOnly(today.Year, 1, 1);
        var to = requestedTo ?? today;

        if (from > to)
            return (from, to, DashboardErrors.InvalidPeriod);

        if (to.DayNumber - from.DayNumber > MaximumPeriodDays)
            return (from, to, DashboardErrors.PeriodTooLong);

        return (from, to, null);
    }

    /// <summary>
    /// One point per calendar month between from and to. Months without ledger activity are returned as zero
    /// so the chart has no gaps and the points always add up to the headline totals.
    /// </summary>
    private static List<DashboardTrendPointDto> BuildTrend(
        DateOnly from,
        DateOnly to,
        IReadOnlyList<LedgerMonthlyTotal> monthlyTotals)
    {
        var revenueByMonth = new Dictionary<(int Year, int Month), decimal>();
        var expensesByMonth = new Dictionary<(int Year, int Month), decimal>();

        foreach (var total in monthlyTotals)
        {
            var key = (total.Year, total.Month);

            if (total.AccountType == LedgerRules.RevenueAccountType)
                revenueByMonth[key] = revenueByMonth.GetValueOrDefault(key) + (total.Credit - total.Debit);
            else if (total.AccountType == LedgerRules.ExpenseAccountType)
                expensesByMonth[key] = expensesByMonth.GetValueOrDefault(key) + (total.Debit - total.Credit);
        }

        var points = new List<DashboardTrendPointDto>();

        for (var month = new DateOnly(from.Year, from.Month, 1);
             month <= to;
             month = month.AddMonths(1))
        {
            var key = (month.Year, month.Month);
            var revenue = revenueByMonth.GetValueOrDefault(key);
            var expenses = expensesByMonth.GetValueOrDefault(key);

            points.Add(new DashboardTrendPointDto
            {
                Period = $"{month.Year:D4}-{month.Month:D2}",
                Revenue = revenue,
                Expenses = expenses,
                Profit = revenue - expenses
            });
        }

        return points;
    }

    private static decimal? ToPercentage(int part, int whole)
    {
        return whole == 0
            ? null
            : Math.Round(part * 100m / whole, 1, MidpointRounding.AwayFromZero);
    }
}
