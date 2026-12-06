using System.Security.Claims;
using ERP.Application.Common.Errors;
using ERP.Application.DTOs.Operations.Timesheets;
using ERP.Application.Services.Interfaces.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ERP.Application.Common.Security;

namespace ERP.API.Controllers;

/// <summary>
/// Records time against tasks and runs the submit/approve workflow.
/// </summary>
[ApiController]
[Route("api/v1/timesheets")]
[Authorize]
public sealed class TimesheetsController : ControllerBase
{
    private readonly ITimeSheetServices _service;

    public TimesheetsController(ITimeSheetServices service)
    {
        _service = service;
    }

    /// <summary>Creates a timesheet entry.</summary>
    [HttpPost]
    [Authorize(Policy = Permissions.Operations.TimesheetsCreate)]
    public async Task<IActionResult> Create(
        CreateTimesheetDto dto,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _service.CreateAsync(dto, userId, ct);

        if (result.IsFailure)
            return BadRequest(result.Error);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Data!.Id },
            result.Data);
    }

    /// <summary>Lists timesheets with filtering and paging.</summary>
    [HttpGet]
    [Authorize(Policy = Permissions.Operations.TimesheetsRead)]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetTimesheetsQueryDto query,
        CancellationToken ct)
    {
        if (query.PageNumber < 1 || query.PageSize < 1)
            return BadRequest(TimesheetErrors.InvalidPagination);

        if (query.DateFrom.HasValue &&
            query.DateTo.HasValue &&
            query.DateFrom > query.DateTo)
            return BadRequest(TimesheetErrors.InvalidDateRange);

        return Ok(await _service.GetAllAsync(query, ct));
    }

    /// <summary>Gets a timesheet by id.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.Operations.TimesheetsRead)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken ct)
    {
        var result = await _service.GetByIdAsync(id, ct);

        return result.IsFailure
            ? NotFound(result.Error)
            : Ok(result.Data);
    }

    /// <summary>Updates a draft timesheet.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.Operations.TimesheetsUpdate)]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateTimesheetDto dto,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _service.UpdateAsync(
            id, dto, userId, ct);

        return result.IsFailure
            ? BadRequest(result.Error)
            : Ok(result.Data);
    }

    /// <summary>Submits a timesheet for approval.</summary>
    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = Permissions.Operations.TimesheetsSubmit)]
    public async Task<IActionResult> Submit(
        Guid id,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _service.SubmitAsync(id, userId, ct);

        return result.IsFailure
            ? BadRequest(result.Error)
            : Ok(result.Data);
    }

    /// <summary>Approves a submitted timesheet.</summary>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = Permissions.Operations.TimesheetsApprove)]
    public async Task<IActionResult> Approve(
        Guid id,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _service.ApproveAsync(id, userId, ct);

        return result.IsFailure
            ? BadRequest(result.Error)
            : Ok(result.Data);
    }

    /// <summary>Rejects a submitted timesheet.</summary>
    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = Permissions.Operations.TimesheetsApprove)]
    public async Task<IActionResult> Reject(
        Guid id,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _service.RejectAsync(id, userId, ct);

        return result.IsFailure
            ? BadRequest(result.Error)
            : Ok(result.Data);
    }

    private bool TryGetUserId(out Guid userId)
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out userId);
    }
}