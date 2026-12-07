using System.Linq.Expressions;
using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Exceptions;
using ERP.Application.Common.Models;
using ERP.Application.DTOs.Dashboards;
using ERP.Application.DTOs.Operations;
using ERP.Application.DTOs.Operations.Tasks;
using ERP.Application.DTOs.Operations.Timesheets;
using ERP.Application.DTOs.Reports;
using ERP.Application.Repositories.Dashboards;
using ERP.Application.Repositories.Operations;
using ERP.Application.Repositories.Reports;
using ERP.Application.Services.Implementations.Dashboards;
using ERP.Application.Services.Implementations.Operations;
using ERP.Application.Services.Implementations.Reports;
using ERP.Domain.Entities.Operations;
using ERP.Domain.Entities.Organization;
using ERP.Domain.Enums;
using Moq;
using TaskStatus = ERP.Domain.Enums.TaskStatus;

namespace ERP.UnitTests;

public class SecurityAndOwnershipTests
{
    [Fact]
    public async Task Timesheet_Create_blocks_impersonating_another_employee_and_derives_caller_id()
    {
        var callerEmployeeId = Guid.NewGuid();
        var otherEmployeeId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var repo = new FakeTimesheetRepo(callerEmployeeId, taskId, managerId: Guid.NewGuid());
        var svc = new TimeSheetServices(repo, new FakeCurrentUser(Guid.NewGuid(), callerEmployeeId, RoleConstants.Employee));

        var impersonateRes = await svc.CreateAsync(
            new CreateTimesheetDto { EmployeeId = otherEmployeeId, TaskItemId = taskId, WorkDate = new DateOnly(2026, 11, 1), Hours = 4m },
            Guid.NewGuid());
        Assert.False(impersonateRes.IsSuccess);
        Assert.Equal(TimesheetErrors.Forbidden, impersonateRes.Error);

        var derivedRes = await svc.CreateAsync(
            new CreateTimesheetDto { EmployeeId = Guid.Empty, TaskItemId = taskId, WorkDate = new DateOnly(2026, 11, 1), Hours = 4m },
            Guid.NewGuid());
        Assert.True(derivedRes.IsSuccess);
        Assert.Equal(callerEmployeeId, derivedRes.Data!.EmployeeId);
    }

    [Fact]
    public async Task Timesheet_Approve_prevents_self_approval_and_out_of_scope_manager_approval()
    {
        var employeeId = Guid.NewGuid();
        var employeeUserId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var otherManagerId = Guid.NewGuid();
        var taskId = Guid.NewGuid();

        var ts = new Timesheet
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            TaskItemId = taskId,
            WorkDate = new DateOnly(2026, 11, 1),
            Hours = 8m,
            Status = TimesheetStatus.Submitted,
            CreatedBy = employeeUserId
        };
        var repo = new FakeTimesheetRepo(employeeId, taskId, managerId, ts);

        // 1) Even a Manager cannot self-approve their own timesheet
        var selfManager = new FakeCurrentUser(employeeUserId, employeeId, RoleConstants.Manager);
        var svcSelf = new TimeSheetServices(repo, selfManager);
        var selfRes = await svcSelf.ApproveAsync(ts.Id, employeeUserId);
        Assert.Equal(TimesheetErrors.CannotSelfReview, selfRes.Error);

        // 2) Different Manager outside assignment scope gets Forbidden
        var wrongManager = new FakeCurrentUser(Guid.NewGuid(), otherManagerId, RoleConstants.Manager);
        var svcWrongMgr = new TimeSheetServices(repo, wrongManager);
        var wrongMgrRes = await svcWrongMgr.ApproveAsync(ts.Id, wrongManager.UserId!.Value);
        Assert.Equal(TimesheetErrors.Forbidden, wrongMgrRes.Error);

        // 3) Assigned Manager of the parent Assignment succeeds
        var assignedManager = new FakeCurrentUser(Guid.NewGuid(), managerId, RoleConstants.Manager);
        var svcMgr = new TimeSheetServices(repo, assignedManager);
        var okRes = await svcMgr.ApproveAsync(ts.Id, assignedManager.UserId!.Value);
        Assert.True(okRes.IsSuccess);
        Assert.Equal(TimesheetStatus.Approved.ToString(), okRes.Data!.Status);
    }

    [Fact]
    public async Task DashboardServices_prevents_horizontal_employee_id_spoofing()
    {
        var callerEmpId = Guid.NewGuid();
        var callerUserId = Guid.NewGuid();
        var victimEmpId = Guid.NewGuid();
        var repo = new StubDashboardRepo();
        var svc = new DashboardServices(
            repo,
            new FixedClock(new DateTimeOffset(2026, 11, 1, 8, 0, 0, TimeSpan.Zero)),
            new FakeCurrentUser(callerUserId, callerEmpId, RoleConstants.Employee));

        var spoofed = await svc.GetEmployeeDashboardAsync(new GetEmployeeDashboardQueryDto { EmployeeId = victimEmpId });
        Assert.Equal(DashboardErrors.Forbidden, spoofed.Error);

        var own = await svc.GetEmployeeDashboardAsync(new GetEmployeeDashboardQueryDto());
        Assert.True(own.IsSuccess);
        Assert.Equal(callerUserId, repo.LastNotificationUserId);
    }

    [Fact]
    public async Task TaskItemServices_restricts_employees_to_their_own_tasks()
    {
        var callerEmpId = Guid.NewGuid();
        var otherEmpId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();
        var assignment = new Assignment { Id = assignmentId, Name = "Audit", ManagerId = Guid.NewGuid() };
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            AssignmentId = assignmentId,
            Assignment = assignment,
            AssigneeId = otherEmpId,
            Title = "Reconcile ledger",
            Status = TaskStatus.ToDo
        };
        var repo = new FakeTaskRepo(task, assignment.ManagerId!.Value);
        var svc = new TaskItemServices(repo, new FakeCurrentUser(Guid.NewGuid(), callerEmpId, RoleConstants.Employee));

        var getRes = await svc.GetByIdAsync(task.Id);
        Assert.Equal(TaskErrors.Forbidden, getRes.Error);

        var statusRes = await svc.UpdateStatusAsync(task.Id, new UpdateTaskStatusDto { Status = "InProgress" });
        Assert.Equal(TaskErrors.Forbidden, statusRes.Error);
    }

    [Fact]
    public async Task AssignmentServices_restricts_managers_to_their_assigned_engagements()
    {
        var callerManagerId = Guid.NewGuid();
        var ownerManagerId = Guid.NewGuid();
        var assignment = new Assignment
        {
            Id = Guid.NewGuid(),
            Name = "Tax Advisory",
            ManagerId = ownerManagerId,
            Status = AssignmentStatus.InProgress,
            RowVersion = [1, 2, 3, 4]
        };
        var repo = new FakeAssignmentRepo(assignment);
        var svc = new AssignmentServices(repo, new FakeCurrentUser(Guid.NewGuid(), callerManagerId, RoleConstants.Manager));

        var getRes = await svc.GetByIdAsync(assignment.Id);
        Assert.Equal(AssignmentErrors.Forbidden, getRes.Error);

        var holdRes = await svc.HoldAsync(assignment.Id, Convert.ToBase64String(assignment.RowVersion));
        Assert.Equal(AssignmentErrors.Forbidden, holdRes.Error);
    }

    [Fact]
    public async Task TaskItemServices_GetWorkload_scopes_to_manager_team_and_denies_employee()
    {
        var managerEmpId = Guid.NewGuid();
        var otherManagerEmpId = Guid.NewGuid();
        var teamEmpId = Guid.NewGuid();
        var otherTeamEmpId = Guid.NewGuid();

        var repo = new FakeTaskRepo(new TaskItem { Id = Guid.NewGuid(), AssignmentId = Guid.NewGuid(), Title = "T1" }, managerEmpId)
        {
            AllEmployees =
            [
                new Employee { Id = teamEmpId, FirstName = "Team", LastName = "Member", IsActive = true },
                new Employee { Id = otherTeamEmpId, FirstName = "Other", LastName = "Member", IsActive = true }
            ],
            ManagerEmployees = [new Employee { Id = teamEmpId, FirstName = "Team", LastName = "Member", IsActive = true }],
            AllTasks =
            [
                new TaskItem { Id = Guid.NewGuid(), AssigneeId = teamEmpId, Status = TaskStatus.ToDo, Assignment = new Assignment { ManagerId = managerEmpId, Name = "A1" } },
                new TaskItem { Id = Guid.NewGuid(), AssigneeId = otherTeamEmpId, Status = TaskStatus.ToDo, Assignment = new Assignment { ManagerId = otherManagerEmpId, Name = "A2" } }
            ],
            ManagerTasks =
            [
                new TaskItem { Id = Guid.NewGuid(), AssigneeId = teamEmpId, Status = TaskStatus.ToDo, Assignment = new Assignment { ManagerId = managerEmpId, Name = "A1" } }
            ]
        };

        var mgrSvc = new TaskItemServices(repo, new FakeCurrentUser(Guid.NewGuid(), managerEmpId, RoleConstants.Manager));
        var mgrWorkload = await mgrSvc.GetWorkloadAsync();
        Assert.Single(mgrWorkload);
        Assert.Equal(teamEmpId, mgrWorkload[0].EmployeeId);
        Assert.True(repo.UsedManagerWorkloadQuery);

        var empSvc = new TaskItemServices(repo, new FakeCurrentUser(Guid.NewGuid(), teamEmpId, RoleConstants.Employee));
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => empSvc.GetWorkloadAsync());

        var adminSvc = new TaskItemServices(repo, new FakeCurrentUser(Guid.NewGuid(), null, RoleConstants.Admin));
        var adminWorkload = await adminSvc.GetWorkloadAsync();
        Assert.Equal(2, adminWorkload.Count);
    }

    [Fact]
    public async Task Direct_application_service_calls_without_authenticated_user_fail_closed()
    {
        var dashRepo = new StubDashboardRepo();
        var dashSvcNull = new DashboardServices(dashRepo, new FixedClock(DateTimeOffset.UtcNow), null);
        Assert.Equal(DashboardErrors.Forbidden, (await dashSvcNull.GetManagementDashboardAsync(new())).Error);
        Assert.Equal(DashboardErrors.Forbidden, (await dashSvcNull.GetFinanceDashboardAsync(new())).Error);
        Assert.Equal(DashboardErrors.Forbidden, (await dashSvcNull.GetManagerDashboardAsync(new() { EmployeeId = Guid.NewGuid() })).Error);
        Assert.Equal(DashboardErrors.Forbidden, (await dashSvcNull.GetEmployeeDashboardAsync(new() { EmployeeId = Guid.NewGuid() })).Error);

        var empId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var mgrId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();

        var tsRepo = new FakeTimesheetRepo(empId, taskId, mgrId, new Timesheet { Id = Guid.NewGuid(), EmployeeId = empId, TaskItemId = taskId, CreatedBy = Guid.NewGuid(), Status = TimesheetStatus.Draft });
        var tsSvcNull = new TimeSheetServices(tsRepo, null);
        Assert.Empty((await tsSvcNull.GetAllAsync(new GetTimesheetsQueryDto())).Items);
        Assert.Equal(TimesheetErrors.Forbidden, (await tsSvcNull.CreateAsync(new CreateTimesheetDto { EmployeeId = empId, TaskItemId = taskId, WorkDate = new DateOnly(2026, 10, 5), Hours = 4m }, Guid.NewGuid())).Error);

        var taskRepo = new FakeTaskRepo(new TaskItem { Id = taskId, AssignmentId = assignmentId, AssigneeId = empId, Title = "T" }, mgrId);
        var taskSvcNull = new TaskItemServices(taskRepo, null);
        Assert.Empty((await taskSvcNull.GetAllAsync(new GetTasksQueryDto())).Items);
        Assert.Equal(TaskErrors.Forbidden, (await taskSvcNull.GetByIdAsync(taskId)).Error);
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => taskSvcNull.GetWorkloadAsync());

        var assignRepo = new FakeAssignmentRepo(new Assignment { Id = assignmentId, ManagerId = mgrId, Name = "A" });
        var assignSvcNull = new AssignmentServices(assignRepo, null);
        Assert.Empty((await assignSvcNull.GetAllAsync(new GetAssignmentsQueryDto())).Items);
        Assert.Equal(AssignmentErrors.Forbidden, (await assignSvcNull.GetByIdAsync(assignmentId)).Error);

        var reportRepoMock = new Mock<IReportRepository>();
        var reportSvcNull = new ReportServices(reportRepoMock.Object, dashRepo, new FixedClock(DateTimeOffset.UtcNow), null);
        Assert.Equal(ReportErrors.Forbidden, (await reportSvcNull.GetOperationalKpisAsync(new GetOperationalKpisQueryDto())).Error);
    }

    [Fact]
    public async Task ReportServices_OperationalKpis_enforces_manager_scope_without_controller_and_avoids_employee_oracle()
    {
        var callerMgrId = Guid.NewGuid();
        var otherMgrId = Guid.NewGuid();
        var nonTeamEmpId = Guid.NewGuid();

        var dashRepo = new StubDashboardRepo();
        var reportRepo = new Mock<IReportRepository>();
        reportRepo.Setup(r => r.GetOperationalSnapshotAsync(It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<DateTime>(), callerMgrId, nonTeamEmpId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OperationalSnapshot(0, 0, 0, 0, 0));
        reportRepo.Setup(r => r.GetWorkloadAsync(callerMgrId, nonTeamEmpId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var mgrSvc = new ReportServices(reportRepo.Object, dashRepo, new FixedClock(DateTimeOffset.UtcNow),
            new FakeCurrentUser(Guid.NewGuid(), callerMgrId, RoleConstants.Manager));

        var spoofedMgr = await mgrSvc.GetOperationalKpisAsync(new GetOperationalKpisQueryDto { ManagerId = otherMgrId });
        Assert.Equal(ReportErrors.Forbidden, spoofedMgr.Error);

        // Non-team employee filter does not trigger global EmployeeExistsAsync oracle -> scoped empty success
        var nonTeamFilter = await mgrSvc.GetOperationalKpisAsync(new GetOperationalKpisQueryDto { EmployeeId = nonTeamEmpId });
        Assert.True(nonTeamFilter.IsSuccess);
        reportRepo.Verify(r => r.GetOperationalSnapshotAsync(It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<DateTime>(), callerMgrId, nonTeamEmpId, It.IsAny<CancellationToken>()), Times.Once);

        var empSvc = new ReportServices(reportRepo.Object, dashRepo, new FixedClock(DateTimeOffset.UtcNow),
            new FakeCurrentUser(Guid.NewGuid(), Guid.NewGuid(), RoleConstants.Employee));
        Assert.Equal(ReportErrors.Forbidden, (await empSvc.GetOperationalKpisAsync(new GetOperationalKpisQueryDto())).Error);
    }

    private sealed class FakeCurrentUser(Guid userId, Guid? employeeId, string role) : ICurrentUser
    {
        public Guid? UserId => userId;
        public Guid? EmployeeId => employeeId;
        public string? Email => "test@finora.local";
        public IReadOnlyList<string> Roles => [role];
        public IReadOnlyList<string> Permissions => [];
        public bool IsAuthenticated => true;
        public bool MustChangePassword => false;
        public bool HasPermission(string permission) => false;
        public bool IsInRole(string r) => string.Equals(role, r, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeTimesheetRepo : ITimeSheetRepository
    {
        private readonly Guid _empId;
        private readonly Guid _taskId;
        private readonly Guid _managerId;
        private readonly List<Timesheet> _items = [];

        public FakeTimesheetRepo(Guid empId, Guid taskId, Guid managerId, Timesheet? seed = null)
        {
            _empId = empId;
            _taskId = taskId;
            _managerId = managerId;
            if (seed is not null)
            {
                seed.Employee = new Employee { Id = empId, FirstName = "Jane", LastName = "Doe" };
                seed.TaskItem = new TaskItem { Id = taskId, Title = "Audit", Assignment = new Assignment { ManagerId = managerId, Name = "A1" } };
                _items.Add(seed);
            }
        }

        public Task AddAsync(Timesheet entity, CancellationToken cancellationToken = default)
        {
            entity.Employee = new Employee { Id = _empId, FirstName = "Jane", LastName = "Doe" };
            entity.TaskItem = new TaskItem { Id = _taskId, Title = "Audit", Assignment = new Assignment { ManagerId = _managerId, Name = "A1" } };
            _items.Add(entity);
            return Task.CompletedTask;
        }
        public Task<Timesheet?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.FirstOrDefault(x => x.Id == id));
        public Task<Timesheet?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.FirstOrDefault(x => x.Id == id));
        public Task<Timesheet?> GetDetailsAsync(Guid id, CancellationToken ct = default) => Task.FromResult(_items.FirstOrDefault(x => x.Id == id));
        public Task<Timesheet?> FindAsync(Expression<Func<Timesheet, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult(_items.AsQueryable().FirstOrDefault(predicate));
        public Task<IReadOnlyList<Timesheet>> GetAllAsync(Expression<Func<Timesheet, bool>>? predicate = null, Func<IQueryable<Timesheet>, IOrderedQueryable<Timesheet>>? orderBy = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Timesheet>>(_items);
        public Task AddRangeAsync(IEnumerable<Timesheet> entities, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<PaginatedList<Timesheet>> GetAllAsync(int pageNumber, int pageSize, Expression<Func<Timesheet, bool>>? predicate = null, Func<IQueryable<Timesheet>, IOrderedQueryable<Timesheet>>? orderBy = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PaginatedList<Timesheet>> GetAllWithDetailsAsync(int pageNumber, int pageSize, Expression<Func<Timesheet, bool>>? predicate = null, Func<IQueryable<Timesheet>, IOrderedQueryable<Timesheet>>? orderBy = null, CancellationToken ct = default) => Task.FromResult(new PaginatedList<Timesheet>([], 0, pageNumber, pageSize));
        public Task<bool> EmployeeExistsAsync(Guid employeeId, CancellationToken ct = default) => Task.FromResult(employeeId == _empId);
        public Task<bool> EmployeeIsActiveAsync(Guid employeeId, CancellationToken ct = default) => Task.FromResult(employeeId == _empId);
        public Task<bool> TaskAssignedToEmployeeAsync(Guid taskId, Guid employeeId, CancellationToken ct = default) => Task.FromResult(taskId == _taskId && employeeId == _empId);
        public Task<Guid?> GetTaskAssignmentManagerIdAsync(Guid taskId, CancellationToken ct = default) => Task.FromResult<Guid?>(_managerId);
        public void Update(Timesheet entity) { }
        public void Delete(Timesheet entity) { }
        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public void SetOriginalRowVersion(Timesheet entity, byte[] rowVersion) { }
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
    }

    private sealed class StubDashboardRepo : IDashboardRepository
    {
        public Guid? LastNotificationUserId { get; private set; }
        public Task<bool> EmployeeExistsAsync(Guid employeeId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<IReadOnlyList<LedgerMonthlyTotal>> GetMonthlyProfitAndLossAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<LedgerMonthlyTotal>>([]);
        public Task<decimal> GetCashBalanceAsync(DateOnly asOf, CancellationToken cancellationToken = default) => Task.FromResult(0m);
        public Task<ReceivablesSnapshot> GetReceivablesAsync(DateOnly asOf, CancellationToken cancellationToken = default) => Task.FromResult(new ReceivablesSnapshot(0m, 0m));
        public Task<OperationalSnapshot> GetOperationalSnapshotAsync(DateOnly from, DateOnly to, DateTime nowUtc, CancellationToken cancellationToken = default) => Task.FromResult(new OperationalSnapshot(0, 0, 0, 0, 0));
        public Task<IReadOnlyList<InvoiceStatusCount>> GetInvoiceStatusCountsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<InvoiceStatusCount>>([]);
        public Task<IReadOnlyList<OverdueInvoiceRow>> GetOverdueInvoicesAsync(DateOnly asOf, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<OverdueInvoiceRow>>([]);
        public Task<IReadOnlyList<RecentPaymentRow>> GetRecentPaymentsAsync(DateOnly from, DateOnly to, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<RecentPaymentRow>>([]);
        public Task<ExpenseSummarySnapshot> GetExpenseSummaryAsync(DateOnly from, DateOnly to, int take, CancellationToken cancellationToken = default) => Task.FromResult(new ExpenseSummarySnapshot(0, 0m, []));
        public Task<TrialBalanceTotals> GetTrialBalanceTotalsAsync(DateOnly asOf, CancellationToken cancellationToken = default) => Task.FromResult(new TrialBalanceTotals(0m, 0m));
        public Task<IReadOnlyList<ManagerAssignmentRow>> GetManagerAssignmentsAsync(Guid managerId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ManagerAssignmentRow>>([]);
        public Task<IReadOnlyList<TaskStatusCount>> GetManagerTaskStatusCountsAsync(Guid managerId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<TaskStatusCount>>([]);
        public Task<IReadOnlyList<TaskRow>> GetManagerUpcomingDeadlinesAsync(Guid managerId, DateTime nowUtc, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<TaskRow>>([]);
        public Task<IReadOnlyList<WorkloadRow>> GetManagerWorkloadAsync(Guid managerId, DateTime nowUtc, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<WorkloadRow>>([]);
        public Task<IReadOnlyList<TaskRow>> GetEmployeeOpenTasksAsync(Guid employeeId, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<TaskRow>>([]);
        public Task<IReadOnlyList<TaskStatusCount>> GetEmployeeTaskStatusCountsAsync(Guid employeeId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<TaskStatusCount>>([]);
        public Task<IReadOnlyList<NotificationRow>> GetRecentNotificationsAsync(Guid recipientId, int take, CancellationToken cancellationToken = default)
        {
            LastNotificationUserId = recipientId;
            return Task.FromResult<IReadOnlyList<NotificationRow>>([]);
        }
    }

    private sealed class FakeTaskRepo(TaskItem task, Guid managerId) : ITaskItemRepository
    {
        public IReadOnlyList<Employee> AllEmployees { get; init; } = [];
        public IReadOnlyList<Employee> ManagerEmployees { get; init; } = [];
        public IReadOnlyList<TaskItem> AllTasks { get; init; } = [];
        public IReadOnlyList<TaskItem> ManagerTasks { get; init; } = [];
        public bool UsedManagerWorkloadQuery { get; private set; }

        public Task<TaskItem?> GetDetailsAsync(Guid id, CancellationToken ct = default) => Task.FromResult<TaskItem?>(id == task.Id ? task : null);
        public Task<TaskItem?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<TaskItem?>(id == task.Id ? task : null);
        public Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<TaskItem?>(id == task.Id ? task : null);
        public Task<bool> AssignmentExistsAsync(Guid id, CancellationToken ct = default) => Task.FromResult(true);
        public Task<bool> AssignmentIsActiveAsync(Guid id, CancellationToken ct = default) => Task.FromResult(true);
        public Task<Guid?> GetAssignmentManagerIdAsync(Guid assignmentId, CancellationToken ct = default) => Task.FromResult<Guid?>(managerId);
        public Task<bool> EmployeeIsActiveAsync(Guid id, CancellationToken ct = default) => Task.FromResult(true);
        public Task<IReadOnlyList<TaskStatusHistory>> GetStatusHistoryAsync(Guid taskId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<TaskStatusHistory>>([]);
        public Task<IReadOnlyList<Employee>> GetWorkloadAsync(CancellationToken ct = default) => Task.FromResult(AllEmployees);
        public Task<IReadOnlyList<TaskItem>> GetTasksForWorkloadAsync(CancellationToken ct = default) => Task.FromResult(AllTasks);
        public Task<IReadOnlyList<Employee>> GetWorkloadForManagerAsync(Guid mgrId, CancellationToken ct = default)
        {
            UsedManagerWorkloadQuery = true;
            return Task.FromResult(ManagerEmployees);
        }
        public Task<IReadOnlyList<TaskItem>> GetTasksForWorkloadByManagerAsync(Guid mgrId, CancellationToken ct = default)
        {
            UsedManagerWorkloadQuery = true;
            return Task.FromResult(ManagerTasks);
        }
        public Task AddHistoryAsync(TaskStatusHistory history, CancellationToken ct = default) => Task.CompletedTask;
        public Task AddAsync(TaskItem entity, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<TaskItem?> FindAsync(Expression<Func<TaskItem, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult<TaskItem?>(null);
        public Task<IReadOnlyList<TaskItem>> GetAllAsync(Expression<Func<TaskItem, bool>>? predicate = null, Func<IQueryable<TaskItem>, IOrderedQueryable<TaskItem>>? orderBy = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<TaskItem>>([]);
        public Task AddRangeAsync(IEnumerable<TaskItem> entities, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<PaginatedList<TaskItem>> GetAllAsync(int pageNumber, int pageSize, Expression<Func<TaskItem, bool>>? predicate = null, Func<IQueryable<TaskItem>, IOrderedQueryable<TaskItem>>? orderBy = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public void Update(TaskItem entity) { }
        public void Delete(TaskItem entity) { }
        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public void SetOriginalRowVersion(TaskItem entity, byte[] rowVersion) { }
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
    }

    private sealed class FakeAssignmentRepo(Assignment assignment) : IAssignmentRepository
    {
        public Task<Assignment?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<Assignment?>(id == assignment.Id ? assignment : null);
        public Task<Assignment?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<Assignment?>(id == assignment.Id ? assignment : null);
        public Task<Assignment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<Assignment?>(id == assignment.Id ? assignment : null);
        public Task<bool> ContractExistsAsync(Guid contractId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<bool> ContractIsActiveAsync(Guid contractId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<bool> ContractedServiceIsAvailableForContractAsync(Guid contractId, Guid contractedServiceId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<bool> HasOpenAssignmentsForContractServiceAsync(Guid contractId, Guid contractedServiceId, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<bool> ManagerExistsAsync(Guid managerId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<bool> ManagerIsActiveAsync(Guid managerId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<bool> HasIncompleteTasksAsync(Guid assignmentId, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task AddAsync(Assignment entity, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Assignment?> FindAsync(Expression<Func<Assignment, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult<Assignment?>(null);
        public Task<IReadOnlyList<Assignment>> GetAllAsync(Expression<Func<Assignment, bool>>? predicate = null, Func<IQueryable<Assignment>, IOrderedQueryable<Assignment>>? orderBy = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Assignment>>([]);
        public Task AddRangeAsync(IEnumerable<Assignment> entities, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<PaginatedList<Assignment>> GetAllAsync(int pageNumber, int pageSize, Expression<Func<Assignment, bool>>? predicate = null, Func<IQueryable<Assignment>, IOrderedQueryable<Assignment>>? orderBy = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public void Update(Assignment entity) { }
        public void Delete(Assignment entity) { }
        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public void SetOriginalRowVersion(Assignment entity, byte[] rowVersion) { }
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
    }
}
