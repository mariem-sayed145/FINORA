using System.Security.Claims;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.BackgroundProcessing;
using ERP.Application.Services.Implementations.BackgroundProcessing;
using ERP.Application.Services.Interfaces.BackgroundProcessing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ERP.Application.Common.Security;

namespace ERP.API.Controllers;

/// <summary>
/// Lets users follow and cancel their own background jobs
/// (SRS-FR-083, SRS-BG-001..007).
/// </summary>
/// <remarks>
/// Implements API endpoints E191–E194. Every endpoint is scoped to the caller:
/// a job belonging to another user is reported as 404 so its existence never
/// leaks (API §28 scope: self). The current user is resolved from the token the
/// same way the notifications controller does it.
/// <para>
/// This module only exposes the read/cancel surface. Job creation belongs to the
/// producers (AI analysis, large reports) which are not implemented yet, and the
/// hosted worker that executes jobs is still an open decision (SRS-BG-007).
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/jobs")]
[Authorize]
public sealed class BackgroundJobsController : ControllerBase
{
    private static readonly string[] AllowedSortValues = ["createdAt", "status"];

    private readonly IBackgroundJobServices _services;

    public BackgroundJobsController(IBackgroundJobServices services)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
    }

    /// <summary>Lists the caller's jobs with filtering and pagination (E191).</summary>
    /// <param name="query">Filter, sort and pagination parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet]
    [Authorize(Policy = Permissions.SystemModule.JobsRead)]
    public async Task<ActionResult<PaginatedList<JobDto>>> GetAll(
        [FromQuery] GetJobsQueryDto query,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var validationError = ValidateListQuery(query);

        if (validationError is not null)
            return validationError;

        var result = await _services.GetAllAsync(userId, query, cancellationToken);
        return Ok(result);
    }

    /// <summary>Returns one of the caller's jobs (E192).</summary>
    /// <param name="id">Job identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.SystemModule.JobsRead)]
    public async Task<ActionResult<JobDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _services.GetByIdAsync(userId, id, cancellationToken);

        return result.IsSuccess && result.Data is not null
            ? Ok(result.Data)
            : MapError(result);
    }

    /// <summary>Returns the result of a completed job (E193).</summary>
    /// <param name="id">Job identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("{id:guid}/result")]
    [Authorize(Policy = Permissions.SystemModule.JobsRead)]
    public async Task<ActionResult<JobResultDto>> GetResult(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _services.GetResultAsync(userId, id, cancellationToken);

        return result.IsSuccess && result.Data is not null
            ? Ok(result.Data)
            : MapError(result);
    }

    /// <summary>Cancels a queued or running job (E194).</summary>
    /// <param name="id">Job identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = Permissions.SystemModule.JobsCancel)]
    public async Task<ActionResult<JobDto>> Cancel(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _services.CancelAsync(userId, id, cancellationToken);

        return result.IsSuccess && result.Data is not null
            ? Accepted(result.Data)
            : MapError(result);
    }

    // ---------------------------------------------------------------- helpers

    private ActionResult<T> MapError<T>(GenericResult<T> result) =>
        result.Error switch
        {
            BackgroundJobErrors.NotFound => NotFound(result),

            BackgroundJobErrors.NotCompleted or
            BackgroundJobErrors.NoResultAvailable or
            BackgroundJobErrors.AlreadyFinished => Conflict(result),

            _ => BadRequest(result)
        };

    private bool TryGetUserId(out Guid userId)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(userIdValue, out userId);
    }

    private static BadRequestObjectResult? ValidateListQuery(GetJobsQueryDto query)
    {
        if (query.PageNumber < 1)
            return new BadRequestObjectResult(
                "PageNumber must be greater than zero.");

        if (query.PageSize is < 1 or > GetJobsQueryDto.MaximumPageSize)
        {
            return new BadRequestObjectResult(
                $"PageSize must be between 1 and {GetJobsQueryDto.MaximumPageSize}.");
        }

        if (!AllowedSortValues.Contains(
                query.SortBy,
                StringComparer.OrdinalIgnoreCase))
        {
            return new BadRequestObjectResult(
                $"SortBy must be one of: {string.Join(", ", AllowedSortValues)}.");
        }

        if (!string.IsNullOrWhiteSpace(query.Status) &&
            !BackgroundJobServices.ApiStatuses.Contains(
                query.Status,
                StringComparer.OrdinalIgnoreCase))
        {
            return new BadRequestObjectResult(
                $"Status must be one of: {string.Join(", ", BackgroundJobServices.ApiStatuses)}.");
        }

        if (query.CreatedFrom.HasValue && query.CreatedTo.HasValue &&
            query.CreatedFrom > query.CreatedTo)
        {
            return new BadRequestObjectResult(
                "CreatedFrom cannot be later than CreatedTo.");
        }

        return null;
    }
}
