using System.Security.Claims;
using ERP.Application.Common.Errors;
using ERP.Application.DTOs.Operations.Timesheets;
using ERP.Application.Services.Interfaces.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers;

/// <summary>Manages employee timesheets and their submission and approval lifecycle.</summary>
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

    /// <summary>Creates a timesheet from the supplied request.</summary>
    [HttpPost]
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

    /// <summary>Lists timesheet records using the supported filters, sorting, and pagination.</summary>
    [HttpGet]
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

    /// <summary>Returns one timesheet by its identifier.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken ct)
    {
        var result = await _service.GetByIdAsync(id, ct);

        return result.IsFailure
            ? NotFound(result.Error)
            : Ok(result.Data);
    }

    /// <summary>Updates the specified timesheet.</summary>
    [HttpPut("{id:guid}")]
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

    /// <summary>Submits the timesheet for review.</summary>
    [HttpPost("{id:guid}/submit")]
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

    /// <summary>Approves the submitted timesheet.</summary>
    [HttpPost("{id:guid}/approve")]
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

    /// <summary>Rejects the submitted timesheet with the supplied reason.</summary>
    [HttpPost("{id:guid}/reject")]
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