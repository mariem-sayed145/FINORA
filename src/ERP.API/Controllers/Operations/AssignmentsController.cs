using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Operations;
using ERP.Application.Services.Interfaces.Operations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ERP.Application.Common.Security;

namespace ERP.API.Controllers.Operations;

/// <summary>
/// Turns contracted services into assignments and tracks their delivery.
/// </summary>
[ApiController]
[Route("api/v1/assignments")]
[Authorize]
public sealed class AssignmentsController : ControllerBase
{
    private static readonly string[] AllowedSortValues =
    [
        "name",
        "createdAt",
        "startDate",
        "dueDate"
    ];

    private readonly IAssignmentServices _services;

    public AssignmentsController(IAssignmentServices services)
    {
        _services = services;
    }

    // E083
    /// <summary>Lists assignments with filtering and paging.</summary>
    [HttpGet]
    [Authorize(Policy = Permissions.Operations.AssignmentsRead)]
    public async Task<ActionResult<PaginatedList<AssignmentDto>>> GetAll(
        [FromQuery] GetAssignmentsQueryDto query,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateListQuery(query);

        if (validationError is not null)
            return validationError;

        return Ok(await _services.GetAllAsync(
            query, cancellationToken));
    }

    // E084
    /// <summary>Creates an assignment from a contracted service.</summary>
    [HttpPost]
    [Authorize(Policy = Permissions.Operations.AssignmentsCreate)]
    public async Task<ActionResult<AssignmentDto>> Create(
        [FromBody] CreateAssignmentDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.CreateAsync(
            dto, cancellationToken);

        if (!result.IsSuccess || result.Data is null)
            return MapError(result.Error);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Data.Id },
            result.Data);
    }

    // E085
    /// <summary>Gets an assignment by id.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.Operations.AssignmentsRead)]
    public async Task<ActionResult<AssignmentDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetByIdAsync(
            id, cancellationToken);

        return ToResult(result);
    }

    // E086
    /// <summary>Assigns the responsible manager.</summary>
    [HttpPost("{id:guid}/assign-manager")]
    [Authorize(Policy = Permissions.Operations.AssignmentsManage)]
    public async Task<ActionResult<AssignmentDto>> AssignManager(
        Guid id,
        [FromBody] AssignManagerDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.AssignManagerAsync(
            id, dto, cancellationToken);

        return ToResult(result);
    }

    // E087
    /// <summary>Puts an assignment on hold.</summary>
    [HttpPost("{id:guid}/hold")]
    [Authorize(Policy = Permissions.Operations.AssignmentsManage)]
    public async Task<ActionResult<AssignmentDto>> Hold(
        Guid id,
        [FromBody] VersionRequestDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.HoldAsync(
            id, dto.Version, cancellationToken);

        return ToResult(result);
    }

    // E088
    /// <summary>Resumes an assignment that is on hold.</summary>
    [HttpPost("{id:guid}/resume")]
    [Authorize(Policy = Permissions.Operations.AssignmentsManage)]
    public async Task<ActionResult<AssignmentDto>> Resume(
        Guid id,
        [FromBody] VersionRequestDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.ResumeAsync(
            id, dto.Version, cancellationToken);

        return ToResult(result);
    }

    // E089
    /// <summary>Cancels an assignment.</summary>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = Permissions.Operations.AssignmentsManage)]
    public async Task<ActionResult<AssignmentDto>> Cancel(
        Guid id,
        [FromBody] VersionRequestDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.CancelAsync(
            id, dto.Version, cancellationToken);

        return ToResult(result);
    }

    // E090
    /// <summary>Marks an assignment as completed.</summary>
    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = Permissions.Operations.AssignmentsManage)]
    public async Task<ActionResult<AssignmentDto>> Complete(
        Guid id,
        [FromBody] VersionRequestDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.CompleteAsync(
            id, dto.Version, cancellationToken);

        return ToResult(result);
    }

    // E091
    /// <summary>Returns the task-based progress of an assignment.</summary>
    [HttpGet("{id:guid}/progress")]
    [Authorize(Policy = Permissions.Operations.AssignmentsRead)]
    public async Task<ActionResult<AssignmentProgressDto>> GetProgress(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetProgressAsync(
            id, cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        return MapProgressError(result.Error);
    }

    private ActionResult<AssignmentProgressDto> MapProgressError(string? error)
    {
        return error switch
        {
            AssignmentErrors.NotFound =>
                NotFound(new { error }),

            AssignmentErrors.VersionConflict =>
                Conflict(new { error }),

            _ =>
                BadRequest(new { error })
        };
    }

    private BadRequestObjectResult? ValidateListQuery(
        GetAssignmentsQueryDto query)
    {
        if (query.PageNumber < 1)
            return BadRequest("PageNumber must be greater than zero.");

        if (query.PageSize is < 1 or > GetAssignmentsQueryDto.MaximumPageSize)
            return BadRequest(
                $"PageSize must be between 1 and {GetAssignmentsQueryDto.MaximumPageSize}.");

        if (!string.IsNullOrWhiteSpace(query.SortBy) &&
            !AllowedSortValues.Contains(
                query.SortBy,
                StringComparer.OrdinalIgnoreCase))
        {
            return BadRequest(
                $"SortBy must be one of: {string.Join(", ", AllowedSortValues)}.");
        }

        if (!string.IsNullOrWhiteSpace(query.Status) &&
            !Enum.TryParse<ERP.Domain.Enums.AssignmentStatus>(
                query.Status, true, out _))
        {
            return BadRequest("Invalid Assignment Status.");
        }

        if (query.StartFrom.HasValue &&
            query.StartTo.HasValue &&
            query.StartFrom.Value > query.StartTo.Value)
        {
            return BadRequest("StartFrom cannot be later than StartTo.");
        }

        return null;
    }

    private ActionResult<AssignmentDto> ToResult(
        GenericResult<AssignmentDto> result)
    {
        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        return MapError(result.Error);
    }

    private ActionResult<AssignmentDto> MapError(string? error)
    {
        return error switch
        {
            AssignmentErrors.NotFound => NotFound(new { error }),

            AssignmentErrors.ContractNotFound or
            AssignmentErrors.ContractedServiceNotFound or
            AssignmentErrors.ManagerNotFound => NotFound(new { error }),

            AssignmentErrors.VersionConflict => Conflict(new { error }),

            AssignmentErrors.ContractNotActive or
            AssignmentErrors.ManagerNotActive or
            AssignmentErrors.CannotHold or
            AssignmentErrors.CannotResume or
            AssignmentErrors.CannotCancel or
            AssignmentErrors.CannotComplete or
            AssignmentErrors.IncompleteTasks => UnprocessableEntity(new { error }),

            _ => BadRequest(new { error })
        };
    }
}

public sealed class VersionRequestDto
{
    public string Version { get; set; } = string.Empty;
}
