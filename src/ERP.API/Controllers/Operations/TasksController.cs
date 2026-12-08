using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Exceptions;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Operations.Tasks;
using ERP.Application.Services.Interfaces.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.Operations;

/// <summary>Manages assignment tasks, task status history, and employee workload.</summary>
[ApiController]
[Route("api/v1/tasks")]
[Authorize]
public sealed class TasksController : ControllerBase
{
    private readonly ITaskItemServices _services;

    public TasksController(ITaskItemServices services)
    {
        _services = services;
    }

    // E092
    /// <summary>Lists task records using the supported filters, sorting, and pagination.</summary>
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Operations.TasksRead)]
    public async Task<ActionResult<PaginatedList<TaskDto>>> GetAll(
        [FromQuery] GetTasksQueryDto query,
        CancellationToken ct)
    {
        if (query.PageNumber < 1 ||
            query.PageSize is < 1 or > GetTasksQueryDto.MaximumPageSize)
            return BadRequest(new { error = TaskErrors.InvalidPagination });

        if (query.DeadlineFrom.HasValue &&
            query.DeadlineTo.HasValue &&
            query.DeadlineFrom > query.DeadlineTo)
            return BadRequest(new { error = TaskErrors.InvalidFilter });

        if (!string.IsNullOrWhiteSpace(query.SortBy) &&
            !new[] { "deadline", "priority", "status", "createdAt" }
                .Contains(query.SortBy, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { error = TaskErrors.InvalidSort });

        return Ok(await _services.GetAllAsync(query, ct));
    }

    // E093
    /// <summary>Creates a task from the supplied request.</summary>
    [HttpPost]
    [Authorize(Policy = PermissionConstants.Operations.TasksCreate)]
    public async Task<ActionResult<TaskDto>> Create(
        CreateTaskDto dto, CancellationToken ct)
    {
        var result = await _services.CreateAsync(dto, ct);

        if (!result.IsSuccess || result.Data == null)
            return MapError<TaskDto>(result.Error);

        return CreatedAtAction(nameof(GetById),
            new { id = result.Data.Id }, result.Data);
    }

    // E094
    /// <summary>Returns one task by its identifier.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Operations.TasksRead)]
    public async Task<ActionResult<TaskDto>> GetById(
        Guid id, CancellationToken ct)
    {
        var result = await _services.GetByIdAsync(id, ct);
        return ToActionResult(result);
    }

    // E095
    /// <summary>Updates the specified task.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Operations.TasksUpdate)]
    public async Task<ActionResult<TaskDto>> Update(
        Guid id, UpdateTaskDto dto, CancellationToken ct)
    {
        var result = await _services.UpdateAsync(id, dto, ct);
        return ToActionResult(result);
    }

    // E096
    /// <summary>Assigns an employee to the specified task.</summary>
    [HttpPost("{id:guid}/assign")]
    [Authorize(Policy = PermissionConstants.Operations.TasksAssign)]
    public async Task<ActionResult<TaskDto>> Assign(
        Guid id, AssignTaskDto dto, CancellationToken ct)
    {
        var result = await _services.AssignAsync(id, dto, ct);
        return ToActionResult(result);
    }

    // E097
    /// <summary>Changes the task status and records the status transition.</summary>
    [HttpPost("{id:guid}/status")]
    [Authorize(Policy = PermissionConstants.Operations.TasksUpdateStatus)]
    public async Task<ActionResult<TaskDto>> UpdateStatus(
        Guid id, UpdateTaskStatusDto dto, CancellationToken ct)
    {
        var result = await _services.UpdateStatusAsync(id, dto, ct);
        return ToActionResult(result);
    }

    // E098
    /// <summary>Returns the status change history for the specified task.</summary>
    [HttpGet("{id:guid}/status-history")]
    [Authorize(Policy = PermissionConstants.Operations.TasksRead)]
    public async Task<ActionResult<IReadOnlyList<TaskStatusHistoryDto>>>
        GetStatusHistory(Guid id, CancellationToken ct)
    {
        var result = await _services.GetStatusHistoryAsync(id, ct);

        if (result.IsSuccess && result.Data != null)
            return Ok(result.Data);

        return MapError<IReadOnlyList<TaskStatusHistoryDto>>(result.Error);
    }

    // E099
    /// <summary>Returns task workload totals grouped by employee.</summary>
    [HttpGet("/api/v1/workload")]
    [Authorize(Policy = PermissionConstants.Operations.WorkloadRead)]
    public async Task<ActionResult<IReadOnlyList<EmployeeWorkloadDto>>>
        GetWorkload(CancellationToken ct)
    {
        try
        {
            return Ok(await _services.GetWorkloadAsync(ct));
        }
        catch (ForbiddenAccessException)
        {
            return Forbid();
        }
    }

    private ActionResult<TaskDto> ToActionResult(
        GenericResult<TaskDto> result)
    {
        if (result.IsSuccess && result.Data != null)
            return Ok(result.Data);

        return MapError<TaskDto>(result.Error);
    }

    private ActionResult<T> MapError<T>(string? error)
    {
        return error switch
        {
            TaskErrors.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { error }),

            TaskErrors.NotFound or
            TaskErrors.AssignmentNotFound or
            TaskErrors.EmployeeNotFound => NotFound(new { error }),

            TaskErrors.VersionConflict => Conflict(new { error }),

            TaskErrors.AssignmentNotActive or
            TaskErrors.EmployeeNotActive or
            TaskErrors.CannotUpdateClosedTask or
            TaskErrors.InvalidStatusTransition or
            TaskErrors.InvalidDeadline => UnprocessableEntity(new { error }),

            _ => BadRequest(new { error })
        };
    }
}