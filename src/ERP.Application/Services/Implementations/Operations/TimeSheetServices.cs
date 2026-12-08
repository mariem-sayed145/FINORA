using System.Linq.Expressions;
using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Exceptions;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Operations.Timesheets;
using ERP.Application.Repositories.Operations;
using ERP.Application.Services.Interfaces.Operations;
using ERP.Domain.Entities.Operations;
using ERP.Domain.Enums;

namespace ERP.Application.Services.Implementations.Operations;

public sealed class TimeSheetServices : ITimeSheetServices
{
    private readonly ITimeSheetRepository _repository;
    private readonly ICurrentUser? _currentUser;

    public TimeSheetServices(
        ITimeSheetRepository repository,
        ICurrentUser? currentUser = null)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<PaginatedList<TimesheetDto>> GetAllAsync(
        GetTimesheetsQueryDto query,
        CancellationToken ct = default)
    {
        if (_currentUser is not { IsAuthenticated: true })
            return new PaginatedList<TimesheetDto>([], 0, query.PageNumber, query.PageSize);

        var predicate = BuildPredicate(query);

        {
            var isOversight =
                _currentUser.IsInRole(RoleConstants.Admin) ||
                _currentUser.IsInRole(RoleConstants.Management);

            if (!isOversight)
            {
                if (!_currentUser.EmployeeId.HasValue)
                {
                    return new PaginatedList<TimesheetDto>(
                        [], 0, query.PageNumber, query.PageSize);
                }

                var callerEmployeeId = _currentUser.EmployeeId.Value;
                var isManager = _currentUser.IsInRole(RoleConstants.Manager);

                if (isManager)
                {
                    predicate = t =>
                        (t.EmployeeId == callerEmployeeId ||
                         (t.TaskItem.Assignment != null &&
                          t.TaskItem.Assignment.ManagerId == callerEmployeeId)) &&
                        (!query.EmployeeId.HasValue || t.EmployeeId == query.EmployeeId.Value) &&
                        (!query.TaskItemId.HasValue || t.TaskItemId == query.TaskItemId.Value) &&
                        (!query.Status.HasValue || t.Status == query.Status.Value) &&
                        (!query.DateFrom.HasValue || t.WorkDate >= query.DateFrom.Value) &&
                        (!query.DateTo.HasValue || t.WorkDate <= query.DateTo.Value);
                }
                else
                {
                    predicate = t =>
                        t.EmployeeId == callerEmployeeId &&
                        (!query.EmployeeId.HasValue || t.EmployeeId == query.EmployeeId.Value) &&
                        (!query.TaskItemId.HasValue || t.TaskItemId == query.TaskItemId.Value) &&
                        (!query.Status.HasValue || t.Status == query.Status.Value) &&
                        (!query.DateFrom.HasValue || t.WorkDate >= query.DateFrom.Value) &&
                        (!query.DateTo.HasValue || t.WorkDate <= query.DateTo.Value);
                }
            }
        }

        var result = await _repository.GetAllWithDetailsAsync(
            query.PageNumber,
            query.PageSize,
            predicate,
            q => ApplySorting(q, query.SortBy, query.Descending),
            ct);

        return new PaginatedList<TimesheetDto>(
            result.Items.Select(Map).ToList(),
            result.TotalCount,
            result.PageNumber,
            result.PageSize);
    }

    public async Task<GenericResult<TimesheetDto>> GetByIdAsync(
        Guid id,
        CancellationToken ct = default)
    {
        if (_currentUser is not { IsAuthenticated: true })
            return Failure(TimesheetErrors.Forbidden);

        var timesheet = await _repository.GetDetailsAsync(id, ct);

        if (timesheet == null)
            return Failure(TimesheetErrors.NotFound);

        {
            var isOversight =
                _currentUser.IsInRole(RoleConstants.Admin) ||
                _currentUser.IsInRole(RoleConstants.Management);

            if (!isOversight)
            {
                var callerEmployeeId = _currentUser.EmployeeId;
                var isOwner = callerEmployeeId.HasValue && timesheet.EmployeeId == callerEmployeeId.Value;
                var isManagingManager = _currentUser.IsInRole(RoleConstants.Manager)
                    && callerEmployeeId.HasValue
                    && timesheet.TaskItem.Assignment?.ManagerId == callerEmployeeId.Value;

                if (!isOwner && !isManagingManager)
                    return Failure(TimesheetErrors.Forbidden);
            }
        }

        return GenericResult<TimesheetDto>.Success(Map(timesheet));
    }

    public async Task<GenericResult<TimesheetDto>> CreateAsync(
        CreateTimesheetDto dto,
        Guid userId,
        CancellationToken ct = default)
    {
        if (dto.Hours <= 0 || dto.Hours > 24)
            return Failure(TimesheetErrors.InvalidHours);

        if (dto.WorkDate == default)
            return Failure(TimesheetErrors.InvalidDateRange);

        // Derive the target EmployeeId from the authenticated user unless Admin creates on behalf of an employee.
        if (_currentUser is not { IsAuthenticated: true })
            return Failure(TimesheetErrors.Forbidden);

        var targetEmployeeId = dto.EmployeeId;
        {
            var isAdmin = _currentUser.IsInRole(RoleConstants.Admin);
            if (!isAdmin)
            {
                if (!_currentUser.EmployeeId.HasValue)
                    return Failure(TimesheetErrors.Forbidden);

                if (dto.EmployeeId != Guid.Empty && dto.EmployeeId != _currentUser.EmployeeId.Value)
                    return Failure(TimesheetErrors.Forbidden);

                targetEmployeeId = _currentUser.EmployeeId.Value;
            }
            else if (targetEmployeeId == Guid.Empty)
            {
                if (!_currentUser.EmployeeId.HasValue)
                    return Failure(TimesheetErrors.EmployeeNotFound);

                targetEmployeeId = _currentUser.EmployeeId.Value;
            }
        }

        if (!await _repository.EmployeeExistsAsync(targetEmployeeId, ct))
            return Failure(TimesheetErrors.EmployeeNotFound);

        if (!await _repository.EmployeeIsActiveAsync(targetEmployeeId, ct))
            return Failure(TimesheetErrors.EmployeeNotActive);

        if (!await _repository.TaskAssignedToEmployeeAsync(
                dto.TaskItemId, targetEmployeeId, ct))
            return Failure(TimesheetErrors.TaskNotAssignedToEmployee);

        var timesheet = new Timesheet
        {
            EmployeeId = targetEmployeeId,
            TaskItemId = dto.TaskItemId,
            WorkDate = dto.WorkDate,
            Hours = dto.Hours,
            Description = Normalize(dto.Description),
            Status = TimesheetStatus.Draft,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };

        await _repository.AddAsync(timesheet, ct);
        await _repository.SaveChangesAsync(ct);

        return await GetByIdAsync(timesheet.Id, ct);
    }

    public async Task<GenericResult<TimesheetDto>> UpdateAsync(
        Guid id,
        UpdateTimesheetDto dto,
        Guid userId,
        CancellationToken ct = default)
    {
        var timesheet = await _repository.GetByIdForUpdateAsync(id, ct);

        if (timesheet == null)
            return Failure(TimesheetErrors.NotFound);

        if (!CanModifyOwnTimesheet(timesheet, userId))
            return Failure(TimesheetErrors.Forbidden);

        if (timesheet.Status != TimesheetStatus.Draft)
            return Failure(TimesheetErrors.CannotUpdateNonDraft);

        if (dto.Hours <= 0 || dto.Hours > 24)
            return Failure(TimesheetErrors.InvalidHours);

        if (!TryDecodeVersion(dto.Version, out var version))
            return Failure(TimesheetErrors.InvalidVersion);

        if (!timesheet.RowVersion.SequenceEqual(version))
            return Failure(TimesheetErrors.VersionConflict);

        timesheet.WorkDate = dto.WorkDate;
        timesheet.Hours = dto.Hours;
        timesheet.Description = Normalize(dto.Description);
        timesheet.UpdatedAt = DateTime.UtcNow;
        timesheet.UpdatedBy = userId;

        _repository.SetOriginalRowVersion(timesheet, version);

        try
        {
            await _repository.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(TimesheetErrors.VersionConflict);
        }

        return await GetByIdAsync(id, ct);
    }

    public Task<GenericResult<TimesheetDto>> SubmitAsync(
        Guid id,
        Guid userId,
        CancellationToken ct = default)
    {
        return ChangeStatusAsync(
            id,
            TimesheetStatus.Draft,
            TimesheetStatus.Submitted,
            userId,
            ct);
    }

    public Task<GenericResult<TimesheetDto>> ApproveAsync(
        Guid id,
        Guid userId,
        CancellationToken ct = default)
    {
        return ChangeStatusAsync(
            id,
            TimesheetStatus.Submitted,
            TimesheetStatus.Approved,
            userId,
            ct);
    }

    public Task<GenericResult<TimesheetDto>> RejectAsync(
        Guid id,
        Guid userId,
        CancellationToken ct = default)
    {
        return ChangeStatusAsync(
            id,
            TimesheetStatus.Submitted,
            TimesheetStatus.Rejected,
            userId,
            ct);
    }

    private async Task<GenericResult<TimesheetDto>> ChangeStatusAsync(
        Guid id,
        TimesheetStatus expectedStatus,
        TimesheetStatus newStatus,
        Guid userId,
        CancellationToken ct)
    {
        var timesheet = await _repository.GetByIdForUpdateAsync(id, ct);

        if (timesheet == null)
            return Failure(TimesheetErrors.NotFound);

        if (newStatus == TimesheetStatus.Submitted)
        {
            if (!CanModifyOwnTimesheet(timesheet, userId))
                return Failure(TimesheetErrors.Forbidden);
        }
        else if (newStatus is TimesheetStatus.Approved or TimesheetStatus.Rejected)
        {
            if (_currentUser is not { IsAuthenticated: true })
                return Failure(TimesheetErrors.Forbidden);

            {
                var callerEmployeeId = _currentUser.EmployeeId;

                // Prevent self-approval regardless of role.
                if (timesheet.CreatedBy == userId ||
                    (callerEmployeeId.HasValue && timesheet.EmployeeId == callerEmployeeId.Value))
                {
                    return Failure(TimesheetErrors.CannotSelfReview);
                }

                var isAdmin = _currentUser.IsInRole(RoleConstants.Admin);
                if (!isAdmin)
                {
                    if (!_currentUser.IsInRole(RoleConstants.Manager) || !callerEmployeeId.HasValue)
                        return Failure(TimesheetErrors.Forbidden);

                    var assignmentManagerId = await _repository.GetTaskAssignmentManagerIdAsync(
                        timesheet.TaskItemId, ct);

                    if (!assignmentManagerId.HasValue || assignmentManagerId.Value != callerEmployeeId.Value)
                        return Failure(TimesheetErrors.Forbidden);
                }
            }
        }

        if (timesheet.Status != expectedStatus)
        {
            return Failure(
                expectedStatus == TimesheetStatus.Draft
                    ? TimesheetErrors.CannotSubmitNonDraft
                    : TimesheetErrors.CannotReviewNonSubmitted);
        }

        timesheet.Status = newStatus;
        timesheet.UpdatedAt = DateTime.UtcNow;
        timesheet.UpdatedBy = userId;

        await _repository.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    private bool CanModifyOwnTimesheet(Timesheet timesheet, Guid userId)
    {
        if (_currentUser is not { IsAuthenticated: true })
            return false;

        if (_currentUser.IsInRole(RoleConstants.Admin))
            return true;

        return _currentUser.EmployeeId.HasValue &&
               timesheet.EmployeeId == _currentUser.EmployeeId.Value;
    }

    private static Expression<Func<Timesheet, bool>> BuildPredicate(
        GetTimesheetsQueryDto query)
    {
        return t =>
            (!query.EmployeeId.HasValue ||
             t.EmployeeId == query.EmployeeId.Value) &&

            (!query.TaskItemId.HasValue ||
             t.TaskItemId == query.TaskItemId.Value) &&

            (!query.Status.HasValue ||
             t.Status == query.Status.Value) &&

            (!query.DateFrom.HasValue ||
             t.WorkDate >= query.DateFrom.Value) &&

            (!query.DateTo.HasValue ||
             t.WorkDate <= query.DateTo.Value);
    }

    private static IOrderedQueryable<Timesheet> ApplySorting(
        IQueryable<Timesheet> query,
        string? sortBy,
        bool descending)
    {
        return (sortBy?.ToLowerInvariant(), descending) switch
        {
            ("workdate", false) =>
                query.OrderBy(t => t.WorkDate).ThenBy(t => t.Id),

            ("workdate", true) =>
                query.OrderByDescending(t => t.WorkDate).ThenByDescending(t => t.Id),

            ("hours", false) =>
                query.OrderBy(t => t.Hours).ThenBy(t => t.Id),

            ("hours", true) =>
                query.OrderByDescending(t => t.Hours).ThenByDescending(t => t.Id),

            ("status", false) =>
                query.OrderBy(t => t.Status).ThenBy(t => t.Id),

            ("status", true) =>
                query.OrderByDescending(t => t.Status).ThenByDescending(t => t.Id),

            _ =>
                query.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
        };
    }

    private static TimesheetDto Map(Timesheet t)
    {
        return new TimesheetDto
        {
            Id = t.Id,
            EmployeeId = t.EmployeeId,
            EmployeeName = $"{t.Employee.FirstName} {t.Employee.LastName}",
            TaskItemId = t.TaskItemId,
            TaskTitle = t.TaskItem.Title,
            AssignmentName = t.TaskItem.Assignment?.Name,
            WorkDate = t.WorkDate,
            Hours = t.Hours,
            Description = t.Description,
            Status = t.Status.ToString(),
            CreatedAt = t.CreatedAt,
            Version = Convert.ToBase64String(t.RowVersion)
        };
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool TryDecodeVersion(
        string? value,
        out byte[] version)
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

    private static GenericResult<TimesheetDto> Failure(string error) =>
        GenericResult<TimesheetDto>.Failure(error);
}
