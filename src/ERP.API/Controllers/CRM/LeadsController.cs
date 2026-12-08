using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Models;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.CRM;
using ERP.Application.Services.Interfaces.CRM;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.CRM;

/// <summary>Manages leads and their qualification lifecycle.</summary>
[ApiController]
[Route("api/v1/leads")]
[Authorize]
public class LeadsController : ControllerBase
{
    private static readonly string[] AllowedSortValues = { "name", "createdAt", "status" };

    private readonly ILeadServices _services;

    public LeadsController(ILeadServices services)
    {
        _services = services;
    }

    /// <summary>Lists lead records using the supported filters, sorting, and pagination.</summary>
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Crm.LeadsRead)]
    public async Task<ActionResult<PaginatedList<LeadDto>>> GetAll(
        [FromQuery] GetLeadsQueryDto query,
        CancellationToken cancellationToken)
    {
        var error = ValidateQuery(query, validatePaging: true);
        if (error is not null)
            return error;

        return Ok(await _services.GetAllPaginatedAsync(query, cancellationToken));
    }

    /// <summary>Lists all lead records without pagination.</summary>
    [HttpGet("all")]
    [Authorize(Policy = PermissionConstants.Crm.LeadsRead)]
    public async Task<ActionResult<IReadOnlyList<LeadDto>>> GetAllUnpaginated(
        [FromQuery] GetLeadsQueryDto query,
        CancellationToken cancellationToken)
    {
        var error = ValidateQuery(query, validatePaging: false);
        if (error is not null)
            return error;

        return Ok(await _services.GetAllAsync(query, cancellationToken));
    }

    /// <summary>Returns one lead by its identifier.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Crm.LeadsRead)]
    public async Task<ActionResult<LeadDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _services.GetByIdAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Creates a lead from the supplied request.</summary>
    [HttpPost]
    [Authorize(Policy = PermissionConstants.Crm.LeadsCreate)]
    public async Task<ActionResult<LeadDto>> Create(
        [FromBody] CreateLeadDto createLeadDto,
        CancellationToken cancellationToken)
    {
        var result = await _services.CreateAsync(createLeadDto, cancellationToken);

        if (!result.IsSuccess || result.Data is null)
            return MapError(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Data.Id }, result.Data);
    }

    /// <summary>Updates the specified lead.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Crm.LeadsUpdate)]
    public async Task<ActionResult<LeadDto>> Update(
        Guid id,
        [FromBody] UpdateLeadDto updateLeadDto,
        CancellationToken cancellationToken)
    {
        var result = await _services.UpdateAsync(id, updateLeadDto, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Records that the lead has been contacted, using the supplied version for concurrency control.</summary>
    [HttpPost("{id:guid}/contact")]
    [Authorize(Policy = PermissionConstants.Crm.LeadsQualify)]
    public async Task<ActionResult<LeadDto>> MarkContacted(
        Guid id,
        [FromBody] LeadNoteDto request,
        CancellationToken cancellationToken)
    {
        var result = await _services.MarkLeadContacted(
            id, request.Note, request.Version, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Qualifies the lead and applies the supplied version for concurrency control.</summary>
    [HttpPost("{id:guid}/qualify")]
    [Authorize(Policy = PermissionConstants.Crm.LeadsQualify)]
    public async Task<ActionResult<LeadDto>> Qualify(
        Guid id,
        [FromBody] LeadNoteDto request,
        CancellationToken cancellationToken)
    {
        var result = await _services.QualifyLeadAsync(
            id, request.Note, request.Version, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Disqualifies the lead with a reason and applies the supplied version for concurrency control.</summary>
    [HttpPost("{id:guid}/disqualify")]
    [Authorize(Policy = PermissionConstants.Crm.LeadsQualify)]
    public async Task<ActionResult<LeadDto>> Disqualify(
        Guid id,
        [FromBody] DisqualifyLeadDto request,
        CancellationToken cancellationToken)
    {
        var result = await _services.DisqualifyLeadAsync(
            id, request.Reason, request.Version, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Reopens the lead for follow-up and applies the supplied version for concurrency control.</summary>
    [HttpPost("{id:guid}/reopen")]
    [Authorize(Policy = PermissionConstants.Crm.LeadsQualify)]
    public async Task<ActionResult<LeadDto>> Reopen(
        Guid id,
        [FromBody] LeadNoteDto request,
        CancellationToken cancellationToken)
    {
        var result = await _services.ReopenLeadAsync(
            id,
            request.Note,
            request.Version,
            cancellationToken);
        return ToActionResult(result);
    }
    private BadRequestObjectResult? ValidateQuery(GetLeadsQueryDto query, bool validatePaging)
    {
        if (validatePaging)
        {
            if (query.PageNumber < 1)
                return BadRequest("PageNumber must be greater than zero.");

            if (query.PageSize < 1 || query.PageSize > GetLeadsQueryDto.MaximumPageSize)
                return BadRequest($"PageSize must be between 1 and {GetLeadsQueryDto.MaximumPageSize}.");
        }

        var hasInvalidSort = !string.IsNullOrWhiteSpace(query.SortBy)
            && !AllowedSortValues.Contains(query.SortBy, StringComparer.OrdinalIgnoreCase);

        return hasInvalidSort
            ? BadRequest($"SortBy must be one of: {string.Join(", ", AllowedSortValues)}.")
            : null;
    }

    private ActionResult<LeadDto> ToActionResult(GenericResult<LeadDto> result)
    {
        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        return MapError(result);
    }

    private ActionResult MapError<T>(GenericResult<T> result)
    {
        return result.Error switch
        {
            LeadErrors.NotFound => NotFound(result),
            LeadErrors.VersionConflict => Conflict(result),
            LeadErrors.Disqualified or LeadErrors.InvalidTransition => UnprocessableEntity(result),
            _ => BadRequest(result)
        };
    }
}
