using System.Linq.Expressions;
using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Exceptions;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Operations;
using ERP.Application.Repositories.Operations;
using ERP.Application.Services.Interfaces.Operations;
using ERP.Domain.Entities.Operations;
using ERP.Domain.Enums;
using TaskStatus = ERP.Domain.Enums.TaskStatus;

namespace ERP.Application.Services.Implementations.Operations;

public sealed class AssignmentServices : IAssignmentServices
{
    private readonly IAssignmentRepository _repository;
    private readonly ICurrentUser? _currentUser;

    public AssignmentServices(
        IAssignmentRepository repository,
        ICurrentUser? currentUser = null)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    // E083 - Get Assignments
    public async Task<PaginatedList<AssignmentDto>> GetAllAsync(
        GetAssignmentsQueryDto query,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser is not { IsAuthenticated: true })
            return new PaginatedList<AssignmentDto>([], 0, query.PageNumber, query.PageSize);

        var scopedQuery = query;
        if (!IsOversightRole())
        {
            if (!_currentUser.IsInRole(RoleConstants.Manager) || !_currentUser.EmployeeId.HasValue)
                return new PaginatedList<AssignmentDto>([], 0, query.PageNumber, query.PageSize);

            scopedQuery = new GetAssignmentsQueryDto
            {
                ContractId = query.ContractId,
                ManagerId = _currentUser.EmployeeId.Value,
                Status = query.Status,
                StartFrom = query.StartFrom,
                StartTo = query.StartTo,
                Search = query.Search,
                SortBy = query.SortBy,
                Descending = query.Descending,
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            };
        }

        var assignments = await _repository.GetAllAsync(
            scopedQuery.PageNumber,
            scopedQuery.PageSize,
            BuildPredicate(scopedQuery),
            items => ApplySorting(
                items,
                scopedQuery.SortBy,
                scopedQuery.Descending),
            cancellationToken);

        var items = assignments.Items
            .Select(MapAssignment)
            .ToList();

        return new PaginatedList<AssignmentDto>(
            items,
            assignments.TotalCount,
            assignments.PageNumber,
            assignments.PageSize);
    }

    // E084 - Create Assignment
    public async Task<GenericResult<AssignmentDto>> CreateAsync(
        CreateAssignmentDto dto,
        CancellationToken cancellationToken = default)
    {
        if (!IsOversightRole())
            return Failure(AssignmentErrors.Forbidden);

        if (string.IsNullOrWhiteSpace(dto.Name))
            return Failure(AssignmentErrors.NameRequired);

        if (dto.ContractId == Guid.Empty)
            return Failure(AssignmentErrors.ContractRequired);

        if (dto.ContractServiceId == Guid.Empty ||
            !await _repository.ContractedServiceIsAvailableForContractAsync(
                dto.ContractId, dto.ContractServiceId, cancellationToken))
            return Failure(AssignmentErrors.ContractedServiceNotFound);

        if (dto.StartDate.HasValue &&
            dto.DueDate.HasValue &&
            dto.DueDate.Value < dto.StartDate.Value)
        {
            return Failure(AssignmentErrors.InvalidDates);
        }

        if (!await _repository.ContractExistsAsync(
                dto.ContractId, cancellationToken))
        {
            return Failure(AssignmentErrors.ContractNotFound);
        }

        if (!await _repository.ContractIsActiveAsync(
                dto.ContractId, cancellationToken))
        {
            return Failure(AssignmentErrors.ContractNotActive);
        }

        if (dto.ManagerId.HasValue)
        {
            if (!await _repository.ManagerExistsAsync(
                    dto.ManagerId.Value, cancellationToken))
            {
                return Failure(AssignmentErrors.ManagerNotFound);
            }

            if (!await _repository.ManagerIsActiveAsync(
                    dto.ManagerId.Value, cancellationToken))
            {
                return Failure(AssignmentErrors.ManagerNotActive);
            }
        }

        var assignment = new Assignment
        {
            Name = dto.Name.Trim(),
            Description = Normalize(dto.Description),
            StartDate = dto.StartDate,
            DueDate = dto.DueDate,
            ContractId = dto.ContractId,
            ContractServiceId = dto.ContractServiceId,
            ManagerId = dto.ManagerId,
            Status = AssignmentStatus.Planned,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.AddAsync(assignment, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return GenericResult<AssignmentDto>.Success(
            MapAssignment(assignment));
    }

    // E085 - Get Assignment By Id
    public async Task<GenericResult<AssignmentDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var assignment = await _repository.GetByIdWithDetailsAsync(
            id, cancellationToken);

        if (assignment is null)
            return Failure(AssignmentErrors.NotFound);

        if (!CanAccessAssignment(assignment))
            return Failure(AssignmentErrors.Forbidden);

        return GenericResult<AssignmentDto>.Success(
            MapAssignment(assignment));
    }

    // E086 - Assign Manager
    public async Task<GenericResult<AssignmentDto>> AssignManagerAsync(
        Guid id,
        AssignManagerDto dto,
        CancellationToken cancellationToken = default)
    {
        if (!IsOversightRole())
            return Failure(AssignmentErrors.Forbidden);

        var assignment = await _repository.GetByIdForUpdateAsync(
            id, cancellationToken);

        if (assignment is null)
            return Failure(AssignmentErrors.NotFound);

        if (!TryDecodeVersion(dto.Version, out var version))
            return Failure(AssignmentErrors.InvalidVersion);

        if (!assignment.RowVersion.SequenceEqual(version))
            return Failure(AssignmentErrors.VersionConflict);

        if (!await _repository.ManagerExistsAsync(
                dto.ManagerId, cancellationToken))
        {
            return Failure(AssignmentErrors.ManagerNotFound);
        }

        if (!await _repository.ManagerIsActiveAsync(
                dto.ManagerId, cancellationToken))
        {
            return Failure(AssignmentErrors.ManagerNotActive);
        }

        assignment.ManagerId = dto.ManagerId;
        assignment.UpdatedAt = DateTime.UtcNow;

        _repository.SetOriginalRowVersion(assignment, version);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(AssignmentErrors.VersionConflict);
        }

        return await GetByIdAsync(id, cancellationToken);
    }

    // E087 - Hold Assignment
    public Task<GenericResult<AssignmentDto>> HoldAsync(
        Guid id,
        string version,
        CancellationToken cancellationToken = default)
    {
        return ChangeStatusAsync(
            id,
            version,
            AssignmentStatus.OnHold,
            cancellationToken);
    }

    // E088 - Resume Assignment
    public async Task<GenericResult<AssignmentDto>> ResumeAsync(
        Guid id,
        string version,
        CancellationToken cancellationToken = default)
    {
        var assignment = await _repository.GetByIdForUpdateAsync(
            id, cancellationToken);

        if (assignment is null)
            return Failure(AssignmentErrors.NotFound);

        if (!CanAccessAssignment(assignment))
            return Failure(AssignmentErrors.Forbidden);

        if (!TryDecodeVersion(version, out var requestedVersion))
            return Failure(AssignmentErrors.InvalidVersion);

        if (!assignment.RowVersion.SequenceEqual(requestedVersion))
            return Failure(AssignmentErrors.VersionConflict);

        if (assignment.Status != AssignmentStatus.OnHold)
            return Failure(AssignmentErrors.CannotResume);

        assignment.Status = AssignmentStatus.InProgress;
        assignment.UpdatedAt = DateTime.UtcNow;

        _repository.SetOriginalRowVersion(
            assignment, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(AssignmentErrors.VersionConflict);
        }

        return await GetByIdAsync(id, cancellationToken);
    }

    // E089 - Cancel Assignment
    public async Task<GenericResult<AssignmentDto>> CancelAsync(
        Guid id,
        string version,
        CancellationToken cancellationToken = default)
    {
        return await ChangeStatusAsync(
            id,
            version,
            AssignmentStatus.Cancelled,
            cancellationToken);
    }

    // E090 - Complete Assignment
    public async Task<GenericResult<AssignmentDto>> CompleteAsync(
        Guid id,
        string version,
        CancellationToken cancellationToken = default)
    {
        var assignment = await _repository.GetByIdForUpdateAsync(
            id, cancellationToken);

        if (assignment is null)
            return Failure(AssignmentErrors.NotFound);

        if (!CanAccessAssignment(assignment))
            return Failure(AssignmentErrors.Forbidden);

        if (!TryDecodeVersion(version, out var requestedVersion))
            return Failure(AssignmentErrors.InvalidVersion);

        if (!assignment.RowVersion.SequenceEqual(requestedVersion))
            return Failure(AssignmentErrors.VersionConflict);

        if (assignment.Status is
            AssignmentStatus.Completed or
            AssignmentStatus.Cancelled or
            AssignmentStatus.OnHold)
        {
            return Failure(AssignmentErrors.CannotComplete);
        }

        if (await _repository.HasIncompleteTasksAsync(
                id, cancellationToken))
        {
            return Failure(AssignmentErrors.IncompleteTasks);
        }

        assignment.Status = AssignmentStatus.Completed;
        assignment.UpdatedAt = DateTime.UtcNow;

        _repository.SetOriginalRowVersion(
            assignment, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(AssignmentErrors.VersionConflict);
        }

        return await GetByIdAsync(id, cancellationToken);
    }

    // E091 - Get Assignment Progress
    public async Task<GenericResult<AssignmentProgressDto>> GetProgressAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var assignment = await _repository.GetByIdWithDetailsAsync(
            id, cancellationToken);

        if (assignment is null)
            return GenericResult<AssignmentProgressDto>.Failure(
                AssignmentErrors.NotFound);

        if (!CanAccessAssignment(assignment))
            return GenericResult<AssignmentProgressDto>.Failure(
                AssignmentErrors.Forbidden);

        var totalTasks = assignment.Tasks.Count;

        var completedTasks = assignment.Tasks.Count(
            t => t.Status == TaskStatus.Completed);

        var remainingTasks = totalTasks - completedTasks;

        var percentage = totalTasks == 0
            ? 0
            : Math.Round(
                (decimal)completedTasks / totalTasks * 100,
                2);

        var progress = new AssignmentProgressDto
        {
            AssignmentId = assignment.Id,
            AssignmentName = assignment.Name,
            Status = assignment.Status.ToString(),
            TotalTasks = totalTasks,
            CompletedTasks = completedTasks,
            RemainingTasks = remainingTasks,
            ProgressPercentage = percentage
        };

        return GenericResult<AssignmentProgressDto>.Success(progress);
    }

    // Shared status transition logic
    private async Task<GenericResult<AssignmentDto>> ChangeStatusAsync(
        Guid id,
        string version,
        AssignmentStatus newStatus,
        CancellationToken cancellationToken)
    {
        var assignment = await _repository.GetByIdForUpdateAsync(
            id, cancellationToken);

        if (assignment is null)
            return Failure(AssignmentErrors.NotFound);

        if (!CanAccessAssignment(assignment))
            return Failure(AssignmentErrors.Forbidden);

        if (!TryDecodeVersion(version, out var requestedVersion))
            return Failure(AssignmentErrors.InvalidVersion);

        if (!assignment.RowVersion.SequenceEqual(requestedVersion))
            return Failure(AssignmentErrors.VersionConflict);

        if (newStatus == AssignmentStatus.OnHold)
        {
            if (assignment.Status is
                AssignmentStatus.Completed or
                AssignmentStatus.Cancelled or
                AssignmentStatus.OnHold)
            {
                return Failure(AssignmentErrors.CannotHold);
            }
        }

        if (newStatus == AssignmentStatus.Cancelled)
        {
            if (assignment.Status is
                AssignmentStatus.Completed or
                AssignmentStatus.Cancelled)
            {
                return Failure(AssignmentErrors.CannotCancel);
            }
        }

        assignment.Status = newStatus;
        assignment.UpdatedAt = DateTime.UtcNow;

        _repository.SetOriginalRowVersion(
            assignment, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(AssignmentErrors.VersionConflict);
        }

        return await GetByIdAsync(id, cancellationToken);
    }

    private static Expression<Func<Assignment, bool>> BuildPredicate(
        GetAssignmentsQueryDto query)
    {
        var search = string.IsNullOrWhiteSpace(query.Search)
            ? null
            : query.Search.Trim();

        AssignmentStatus? status = null;

        if (!string.IsNullOrWhiteSpace(query.Status) &&
            Enum.TryParse<AssignmentStatus>(
                query.Status, true, out var parsedStatus))
        {
            status = parsedStatus;
        }

        return assignment =>
            (!query.ContractId.HasValue ||
             assignment.ContractId == query.ContractId.Value) &&

            (!query.ManagerId.HasValue ||
             assignment.ManagerId == query.ManagerId.Value) &&

            (!status.HasValue ||
             assignment.Status == status.Value) &&

            (!query.StartFrom.HasValue ||
             (assignment.StartDate.HasValue &&
              assignment.StartDate.Value >= query.StartFrom.Value)) &&

            (!query.StartTo.HasValue ||
             (assignment.StartDate.HasValue &&
              assignment.StartDate.Value <= query.StartTo.Value)) &&

            (search == null ||
             assignment.Name.Contains(search) ||
             (assignment.Description != null &&
              assignment.Description.Contains(search)));
    }

    private static IOrderedQueryable<Assignment> ApplySorting(
        IQueryable<Assignment> assignments,
        string? sortBy,
        bool descending)
    {
        return (sortBy?.Trim().ToLowerInvariant(), descending) switch
        {
            ("name", false) =>
                assignments.OrderBy(a => a.Name).ThenBy(a => a.Id),

            ("name", true) =>
                assignments.OrderByDescending(a => a.Name)
                    .ThenByDescending(a => a.Id),

            ("duedate", false) =>
                assignments.OrderBy(a => a.DueDate).ThenBy(a => a.Id),

            ("duedate", true) =>
                assignments.OrderByDescending(a => a.DueDate)
                    .ThenByDescending(a => a.Id),

            ("startdate", false) =>
                assignments.OrderBy(a => a.StartDate).ThenBy(a => a.Id),

            ("startdate", true) =>
                assignments.OrderByDescending(a => a.StartDate)
                    .ThenByDescending(a => a.Id),

            ("createdat", false) =>
                assignments.OrderBy(a => a.CreatedAt).ThenBy(a => a.Id),

            _ =>
                assignments.OrderByDescending(a => a.CreatedAt)
                    .ThenByDescending(a => a.Id)
        };
    }

    private static AssignmentDto MapAssignment(Assignment assignment)
    {
        return new AssignmentDto
        {
            Id = assignment.Id,
            Name = assignment.Name,
            Description = assignment.Description,
            Status = assignment.Status.ToString(),

            StartDate = assignment.StartDate,
            DueDate = assignment.DueDate,

            ContractId = assignment.ContractId,
            ContractServiceId = assignment.ContractServiceId,
            ContractNumber = assignment.Contract?.ContractNumber,
            ContractTitle = assignment.Contract?.Title,

            ManagerId = assignment.ManagerId,
            ManagerName = assignment.Manager == null
                ? null
                : $"{assignment.Manager.FirstName} {assignment.Manager.LastName}",

            TotalTasks = assignment.Tasks?.Count ?? 0,

            CompletedTasks = assignment.Tasks?
                .Count(t => t.Status == TaskStatus.Completed) ?? 0,

            CreatedAt = assignment.CreatedAt,

            Version = Convert.ToBase64String(assignment.RowVersion)
        };
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static bool TryDecodeVersion(
        string? version,
        out byte[] rowVersion)
    {
        rowVersion = [];

        if (string.IsNullOrWhiteSpace(version))
            return false;

        try
        {
            rowVersion = Convert.FromBase64String(version);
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

    private bool CanAccessAssignment(Assignment assignment)
    {
        if (_currentUser is not { IsAuthenticated: true })
            return false;

        if (IsOversightRole())
            return true;

        return _currentUser.IsInRole(RoleConstants.Manager) &&
               _currentUser.EmployeeId.HasValue &&
               assignment.ManagerId == _currentUser.EmployeeId.Value;
    }

    private static GenericResult<AssignmentDto> Failure(string error)
    {
        return GenericResult<AssignmentDto>.Failure(error);
    }
}
