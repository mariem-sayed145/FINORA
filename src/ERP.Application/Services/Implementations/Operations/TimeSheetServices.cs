using System.Linq.Expressions;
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

    public TimeSheetServices(ITimeSheetRepository repository)
    {
        _repository = repository;
    }

    public async Task<PaginatedList<TimesheetDto>> GetAllAsync(
        GetTimesheetsQueryDto query,
        CancellationToken ct = default)
    {
        var predicate = BuildPredicate(query);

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
        var timesheet = await _repository.GetDetailsAsync(id, ct);

        return timesheet == null
            ? Failure(TimesheetErrors.NotFound)
            : GenericResult<TimesheetDto>.Success(Map(timesheet));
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

        if (!await _repository.EmployeeExistsAsync(dto.EmployeeId, ct))
            return Failure(TimesheetErrors.EmployeeNotFound);

        if (!await _repository.EmployeeIsActiveAsync(dto.EmployeeId, ct))
            return Failure(TimesheetErrors.EmployeeNotActive);

        if (!await _repository.TaskAssignedToEmployeeAsync(
                dto.TaskItemId, dto.EmployeeId, ct))
            return Failure(TimesheetErrors.TaskNotAssignedToEmployee);

        var timesheet = new Timesheet
        {
            EmployeeId = dto.EmployeeId,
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