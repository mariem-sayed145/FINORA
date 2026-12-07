using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Operations;
using ERP.Application.Services.Interfaces.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.Operations;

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
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Operations.AssignmentsRead)]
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
    [HttpPost]
    [Authorize(Policy = PermissionConstants.Operations.AssignmentsCreate)]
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
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Operations.AssignmentsRead)]
    public async Task<ActionResult<AssignmentDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetByIdAsync(
            id, cancellationToken);

        return ToResult(result);
    }

    // E086
    [HttpPost("{id:guid}/assign-manager")]
    [Authorize(Policy = PermissionConstants.Operations.AssignmentsAssignManager)]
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
    [HttpPost("{id:guid}/hold")]
    [Authorize(Policy = PermissionConstants.Operations.AssignmentsManageLifecycle)]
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
    [HttpPost("{id:guid}/resume")]
    [Authorize(Policy = PermissionConstants.Operations.AssignmentsManageLifecycle)]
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
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = PermissionConstants.Operations.AssignmentsManageLifecycle)]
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
    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = PermissionConstants.Operations.AssignmentsManageLifecycle)]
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
    [HttpGet("{id:guid}/progress")]
    [Authorize(Policy = PermissionConstants.Operations.AssignmentsRead)]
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
            AssignmentErrors.Forbidden =>
                StatusCode(StatusCodes.Status403Forbidden, new { error }),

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
            AssignmentErrors.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { error }),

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
