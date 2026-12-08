using System.Linq.Expressions;
using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Exceptions;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Operations.Tasks;
using ERP.Application.Repositories.Operations;
using ERP.Application.Services.Interfaces.Operations;
using ERP.Domain.Entities.Operations;
using ERP.Domain.Enums;
using TaskStatus = ERP.Domain.Enums.TaskStatus;

namespace ERP.Application.Services.Implementations.Operations;

public sealed class TaskItemServices : ITaskItemServices
{
    private readonly ITaskItemRepository _repository;
    private readonly ICurrentUser? _currentUser;

    public TaskItemServices(
        ITaskItemRepository repository,
        ICurrentUser? currentUser = null)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<PaginatedList<TaskDto>> GetAllAsync(
        GetTasksQueryDto query, CancellationToken ct = default)
    {
        if (_currentUser is not { IsAuthenticated: true })
            return new PaginatedList<TaskDto>([], 0, query.PageNumber, query.PageSize);

        var predicate = BuildPredicate(query);

        if (!IsOversightRole())
        {
            if (!_currentUser.EmployeeId.HasValue)
                return new PaginatedList<TaskDto>([], 0, query.PageNumber, query.PageSize);

            var callerEmpId = _currentUser.EmployeeId.Value;
            var isManager = _currentUser.IsInRole(RoleConstants.Manager);
            var basePredicate = predicate;

            if (isManager)
            {
                predicate = task =>
                    (task.AssigneeId == callerEmpId || task.Assignment.ManagerId == callerEmpId) &&
                    (!query.AssignmentId.HasValue || task.AssignmentId == query.AssignmentId.Value) &&
                    (!query.AssigneeEmployeeId.HasValue || task.AssigneeId == query.AssigneeEmployeeId.Value) &&
                    (!query.Status.HasValue || task.Status == query.Status.Value) &&
                    (!query.Priority.HasValue || task.Priority == query.Priority.Value) &&
                    (!query.DeadlineFrom.HasValue || (task.DueAt.HasValue && task.DueAt.Value >= query.DeadlineFrom.Value.ToDateTime(TimeOnly.MinValue))) &&
                    (!query.DeadlineTo.HasValue || (task.DueAt.HasValue && task.DueAt.Value < query.DeadlineTo.Value.AddDays(1).ToDateTime(TimeOnly.MinValue))) &&
                    (!query.Overdue.HasValue || (query.Overdue.Value
                        ? task.DueAt.HasValue && task.DueAt.Value < DateTime.UtcNow.Date && task.Status != TaskStatus.Completed && task.Status != TaskStatus.Cancelled
                        : !task.DueAt.HasValue || task.DueAt.Value >= DateTime.UtcNow.Date || task.Status == TaskStatus.Completed || task.Status == TaskStatus.Cancelled)) &&
                    (string.IsNullOrWhiteSpace(query.Search) || task.Title.Contains(query.Search.Trim()));
            }
            else
            {
                predicate = task =>
                    task.AssigneeId == callerEmpId &&
                    (!query.AssignmentId.HasValue || task.AssignmentId == query.AssignmentId.Value) &&
                    (!query.AssigneeEmployeeId.HasValue || task.AssigneeId == query.AssigneeEmployeeId.Value) &&
                    (!query.Status.HasValue || task.Status == query.Status.Value) &&
                    (!query.Priority.HasValue || task.Priority == query.Priority.Value) &&
                    (!query.DeadlineFrom.HasValue || (task.DueAt.HasValue && task.DueAt.Value >= query.DeadlineFrom.Value.ToDateTime(TimeOnly.MinValue))) &&
                    (!query.DeadlineTo.HasValue || (task.DueAt.HasValue && task.DueAt.Value < query.DeadlineTo.Value.AddDays(1).ToDateTime(TimeOnly.MinValue))) &&
                    (!query.Overdue.HasValue || (query.Overdue.Value
                        ? task.DueAt.HasValue && task.DueAt.Value < DateTime.UtcNow.Date && task.Status != TaskStatus.Completed && task.Status != TaskStatus.Cancelled
                        : !task.DueAt.HasValue || task.DueAt.Value >= DateTime.UtcNow.Date || task.Status == TaskStatus.Completed || task.Status == TaskStatus.Cancelled)) &&
                    (string.IsNullOrWhiteSpace(query.Search) || task.Title.Contains(query.Search.Trim()));
            }
        }

        var result = await _repository.GetAllAsync(
            query.PageNumber,
            query.PageSize,
            predicate,
            q => ApplySorting(q, query.SortBy, query.Descending),
            ct);

        var items = new List<TaskDto>();

        foreach (var task in result.Items)
        {
            var details = await _repository.GetDetailsAsync(task.Id, ct);
            if (details != null)
                items.Add(Map(details));
        }

        return new PaginatedList<TaskDto>(
            items, result.TotalCount, result.PageNumber, result.PageSize);
    }

    public async Task<GenericResult<TaskDto>> CreateAsync(
        CreateTaskDto dto, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Title))
            return Failure(TaskErrors.TitleRequired);

        if (dto.Deadline < DateOnly.FromDateTime(DateTime.UtcNow))
            return Failure(TaskErrors.InvalidDeadline);

        if (!await _repository.AssignmentExistsAsync(dto.AssignmentId, ct))
            return Failure(TaskErrors.AssignmentNotFound);

        if (!await _repository.AssignmentIsActiveAsync(dto.AssignmentId, ct))
            return Failure(TaskErrors.AssignmentNotActive);

        if (_currentUser is not { IsAuthenticated: true })
            return Failure(TaskErrors.Forbidden);

        if (!IsOversightRole())
        {
            var managerId = await _repository.GetAssignmentManagerIdAsync(dto.AssignmentId, ct);
            if (!_currentUser.EmployeeId.HasValue || !managerId.HasValue || managerId.Value != _currentUser.EmployeeId.Value)
                return Failure(TaskErrors.Forbidden);
        }

        var task = new TaskItem
        {
            AssignmentId = dto.AssignmentId,
            Title = dto.Title.Trim(),
            Description = Normalize(dto.Description),
            Priority = dto.Priority,
            DueAt = dto.Deadline.ToDateTime(TimeOnly.MinValue),
            Status = TaskStatus.ToDo,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.AddAsync(task, ct);
        await _repository.SaveChangesAsync(ct);

        return await GetByIdAsync(task.Id, ct);
    }

    public async Task<GenericResult<TaskDto>> GetByIdAsync(
        Guid id, CancellationToken ct = default)
    {
        var task = await _repository.GetDetailsAsync(id, ct);

        if (task == null)
            return Failure(TaskErrors.NotFound);

        if (!CanReadTask(task))
            return Failure(TaskErrors.Forbidden);

        return GenericResult<TaskDto>.Success(Map(task));
    }

    public async Task<GenericResult<TaskDto>> UpdateAsync(
        Guid id, UpdateTaskDto dto, CancellationToken ct = default)
    {
        var task = await _repository.GetByIdForUpdateAsync(id, ct);

        if (task == null)
            return Failure(TaskErrors.NotFound);

        if (!await CanManageTaskAssignmentAsync(task.AssignmentId, ct))
            return Failure(TaskErrors.Forbidden);

        if (task.Status is TaskStatus.Completed or TaskStatus.Cancelled)
            return Failure(TaskErrors.CannotUpdateClosedTask);

        if (string.IsNullOrWhiteSpace(dto.Title))
            return Failure(TaskErrors.TitleRequired);

        if (dto.Deadline < DateOnly.FromDateTime(DateTime.UtcNow))
            return Failure(TaskErrors.InvalidDeadline);

        if (!TryDecodeVersion(dto.Version, out var version))
            return Failure(TaskErrors.InvalidVersion);

        if (!task.RowVersion.SequenceEqual(version))
            return Failure(TaskErrors.VersionConflict);

        task.Title = dto.Title.Trim();
        task.Description = Normalize(dto.Description);
        task.Priority = dto.Priority;
        task.DueAt = dto.Deadline.ToDateTime(TimeOnly.MinValue);
        task.UpdatedAt = DateTime.UtcNow;

        _repository.SetOriginalRowVersion(task, version);

        try
        {
            await _repository.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(TaskErrors.VersionConflict);
        }

        return await GetByIdAsync(id, ct);
    }

    public async Task<GenericResult<TaskDto>> AssignAsync(
        Guid id, AssignTaskDto dto, CancellationToken ct = default)
    {
        var task = await _repository.GetByIdForUpdateAsync(id, ct);

        if (task == null)
            return Failure(TaskErrors.NotFound);

        if (!await CanManageTaskAssignmentAsync(task.AssignmentId, ct))
            return Failure(TaskErrors.Forbidden);

        if (!await _repository.EmployeeIsActiveAsync(dto.EmployeeId, ct))
            return Failure(TaskErrors.EmployeeNotActive);

        task.AssigneeId = dto.EmployeeId;
        task.UpdatedAt = DateTime.UtcNow;

        await _repository.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    public async Task<GenericResult<TaskDto>> UpdateStatusAsync(
        Guid id, UpdateTaskStatusDto dto, CancellationToken ct = default)
    {
        var task = await _repository.GetByIdForUpdateAsync(id, ct);

        if (task == null)
            return Failure(TaskErrors.NotFound);

        if (!await CanUpdateTaskStatusAsync(task, ct))
            return Failure(TaskErrors.Forbidden);

        if (!Enum.TryParse<TaskStatus>(dto.Status, true, out var newStatus))
            return Failure(TaskErrors.InvalidStatusTransition);

        var oldStatus = task.Status;

        var valid = oldStatus switch
        {
            TaskStatus.ToDo =>
                newStatus is TaskStatus.InProgress or TaskStatus.Cancelled,

            TaskStatus.InProgress =>
                newStatus is TaskStatus.Blocked or TaskStatus.Completed
                    or TaskStatus.Cancelled,

            TaskStatus.Blocked =>
                newStatus is TaskStatus.InProgress or TaskStatus.Cancelled,

            _ => false
        };

        if (!valid || oldStatus == newStatus)
            return Failure(TaskErrors.InvalidStatusTransition);

        task.Status = newStatus;
        task.CompletedAt = newStatus == TaskStatus.Completed
            ? DateTime.UtcNow
            : null;
        task.UpdatedAt = DateTime.UtcNow;

        await _repository.AddHistoryAsync(new TaskStatusHistory
        {
            TaskItemId = task.Id,
            PreviousStatus = oldStatus,
            NewStatus = newStatus,
            ChangedByEmployeeId = _currentUser?.EmployeeId,
            ChangedAt = DateTime.UtcNow,
            Comment = Normalize(dto.Comment)
        }, ct);

        await _repository.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    public async Task<GenericResult<IReadOnlyList<TaskStatusHistoryDto>>>
        GetStatusHistoryAsync(Guid id, CancellationToken ct = default)
    {
        var task = await _repository.GetDetailsAsync(id, ct);
        if (task == null)
            return GenericResult<IReadOnlyList<TaskStatusHistoryDto>>
                .Failure(TaskErrors.NotFound);

        if (!CanReadTask(task))
            return GenericResult<IReadOnlyList<TaskStatusHistoryDto>>
                .Failure(TaskErrors.Forbidden);

        var history = await _repository.GetStatusHistoryAsync(id, ct);

        var result = history.Select(h => new TaskStatusHistoryDto
        {
            Id = h.Id,
            PreviousStatus = h.PreviousStatus?.ToString(),
            NewStatus = h.NewStatus.ToString(),
            ChangedByEmployeeId = h.ChangedByEmployeeId,
            ChangedByEmployeeName = h.ChangedByEmployee == null
                ? null
                : $"{h.ChangedByEmployee.FirstName} {h.ChangedByEmployee.LastName}",
            ChangedAt = h.ChangedAt,
            Comment = h.Comment
        }).ToList();

        return GenericResult<IReadOnlyList<TaskStatusHistoryDto>>
            .Success(result);
    }

    public async Task<IReadOnlyList<EmployeeWorkloadDto>> GetWorkloadAsync(
        CancellationToken ct = default)
    {
        if (_currentUser is not { IsAuthenticated: true })
            throw new ForbiddenAccessException("Authentication is required to view workload.");

        IReadOnlyList<ERP.Domain.Entities.Organization.Employee> employees;
        IReadOnlyList<TaskItem> tasks;

        if (IsOversightRole())
        {
            employees = await _repository.GetWorkloadAsync(ct);
            tasks = await _repository.GetTasksForWorkloadAsync(ct);
        }
        else if (_currentUser.IsInRole(RoleConstants.Manager) && _currentUser.EmployeeId.HasValue)
        {
            var managerId = _currentUser.EmployeeId.Value;
            employees = await _repository.GetWorkloadForManagerAsync(managerId, ct);
            tasks = await _repository.GetTasksForWorkloadByManagerAsync(managerId, ct);
        }
        else
        {
            throw new ForbiddenAccessException("You do not have permission to view workload.");
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return employees.Select(employee =>
        {
            var assigned = tasks.Where(t => t.AssigneeId == employee.Id).ToList();

            return new EmployeeWorkloadDto
            {
                EmployeeId = employee.Id,
                EmployeeName = $"{employee.FirstName} {employee.LastName}",
                TotalTasks = assigned.Count,
                ToDoTasks = assigned.Count(t => t.Status == TaskStatus.ToDo),
                InProgressTasks = assigned.Count(t => t.Status == TaskStatus.InProgress),
                BlockedTasks = assigned.Count(t => t.Status == TaskStatus.Blocked),
                CompletedTasks = assigned.Count(t => t.Status == TaskStatus.Completed),
                OverdueTasks = assigned.Count(t =>
                    t.DueAt.HasValue &&
                    DateOnly.FromDateTime(t.DueAt.Value) < today &&
                    t.Status != TaskStatus.Completed &&
                    t.Status != TaskStatus.Cancelled)
            };
        }).ToList();
    }

    private static Expression<Func<TaskItem, bool>> BuildPredicate(
        GetTasksQueryDto query)
    {
        var search = Normalize(query.Search);
        var today = DateTime.UtcNow.Date;

        return task =>
            (!query.AssignmentId.HasValue ||
             task.AssignmentId == query.AssignmentId.Value) &&
            (!query.AssigneeEmployeeId.HasValue ||
             task.AssigneeId == query.AssigneeEmployeeId.Value) &&
            (!query.Status.HasValue || task.Status == query.Status.Value) &&
            (!query.Priority.HasValue || task.Priority == query.Priority.Value) &&
            (!query.DeadlineFrom.HasValue ||
             (task.DueAt.HasValue &&
              task.DueAt.Value >= query.DeadlineFrom.Value.ToDateTime(TimeOnly.MinValue))) &&
            (!query.DeadlineTo.HasValue ||
             (task.DueAt.HasValue &&
              task.DueAt.Value < query.DeadlineTo.Value.AddDays(1)
                  .ToDateTime(TimeOnly.MinValue))) &&
            (!query.Overdue.HasValue ||
             (query.Overdue.Value
                 ? task.DueAt.HasValue && task.DueAt.Value < today &&
                   task.Status != TaskStatus.Completed &&
                   task.Status != TaskStatus.Cancelled
                 : !task.DueAt.HasValue || task.DueAt.Value >= today ||
                   task.Status == TaskStatus.Completed ||
                   task.Status == TaskStatus.Cancelled)) &&
            (search == null || task.Title.Contains(search));
    }

    private static IOrderedQueryable<TaskItem> ApplySorting(
        IQueryable<TaskItem> query, string? sortBy, bool descending)
    {
        return (sortBy?.ToLowerInvariant(), descending) switch
        {
            ("deadline", false) => query.OrderBy(t => t.DueAt).ThenBy(t => t.Id),
            ("deadline", true) => query.OrderByDescending(t => t.DueAt).ThenByDescending(t => t.Id),
            ("priority", false) => query.OrderBy(t => t.Priority).ThenBy(t => t.Id),
            ("priority", true) => query.OrderByDescending(t => t.Priority).ThenByDescending(t => t.Id),
            ("status", false) => query.OrderBy(t => t.Status).ThenBy(t => t.Id),
            ("status", true) => query.OrderByDescending(t => t.Status).ThenByDescending(t => t.Id),
            ("createdat", false) => query.OrderBy(t => t.CreatedAt).ThenBy(t => t.Id),
            _ => query.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
        };
    }

    private static TaskDto Map(TaskItem task)
    {
        return new TaskDto
        {
            Id = task.Id,
            AssignmentId = task.AssignmentId,
            AssignmentName = task.Assignment?.Name ?? string.Empty,
            Title = task.Title,
            Description = task.Description,
            Status = task.Status.ToString(),
            Priority = task.Priority.ToString(),
            Deadline = task.DueAt.HasValue
                ? DateOnly.FromDateTime(task.DueAt.Value)
                : null,
            AssigneeEmployeeId = task.AssigneeId,
            AssigneeName = task.Assignee == null
                ? null
                : $"{task.Assignee.FirstName} {task.Assignee.LastName}",
            CompletedAt = task.CompletedAt,
            CreatedAt = task.CreatedAt,
            Version = Convert.ToBase64String(task.RowVersion)
        };
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool TryDecodeVersion(string? value, out byte[] version)
    {
        version = [];

        try
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;

            version = Convert.FromBase64String(value);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private bool IsOversightRole() =>
        _currentUser is { IsAuthenticated: true } &&
        (_currentUser.IsInRole(RoleConstants.Admin) ||
         _currentUser.IsInRole(RoleConstants.Management));

    private bool CanReadTask(TaskItem task)
    {
        if (_currentUser is not { IsAuthenticated: true })
            return false;

        if (IsOversightRole())
            return true;

        if (!_currentUser.EmployeeId.HasValue)
            return false;

        var empId = _currentUser.EmployeeId.Value;
        return task.AssigneeId == empId ||
               (_currentUser.IsInRole(RoleConstants.Manager) && task.Assignment?.ManagerId == empId);
    }

    private async Task<bool> CanManageTaskAssignmentAsync(Guid assignmentId, CancellationToken ct)
    {
        if (_currentUser is not { IsAuthenticated: true })
            return false;

        if (IsOversightRole())
            return true;

        if (!_currentUser.IsInRole(RoleConstants.Manager) || !_currentUser.EmployeeId.HasValue)
            return false;

        var managerId = await _repository.GetAssignmentManagerIdAsync(assignmentId, ct);
        return managerId.HasValue && managerId.Value == _currentUser.EmployeeId.Value;
    }

    private async Task<bool> CanUpdateTaskStatusAsync(TaskItem task, CancellationToken ct)
    {
        if (_currentUser is not { IsAuthenticated: true })
            return false;

        if (IsOversightRole())
            return true;

        if (!_currentUser.EmployeeId.HasValue)
            return false;

        var empId = _currentUser.EmployeeId.Value;
        if (task.AssigneeId == empId)
            return true;

        return _currentUser.IsInRole(RoleConstants.Manager) &&
               await CanManageTaskAssignmentAsync(task.AssignmentId, ct);
    }

    private static GenericResult<TaskDto> Failure(string error) =>
        GenericResult<TaskDto>.Failure(error);
}