using ERP.Application.Common.Models;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.CRM;
using ERP.Application.Services.Interfaces.CRM;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.CRM;

[ApiController]
[Route("api/v1/leads")]
public class LeadsController : ControllerBase
{
    private static readonly string[] AllowedSortValues = { "name", "createdAt", "status" };

    private readonly ILeadServices _services;

    public LeadsController(ILeadServices services)
    {
        _services = services;
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedList<LeadDto>>> GetAll(
        [FromQuery] GetLeadsQueryDto query,
        CancellationToken cancellationToken)
    {
        var error = ValidateQuery(query, validatePaging: true);
        if (error is not null)
            return error;

        return Ok(await _services.GetAllPaginatedAsync(query, cancellationToken));
    }

    [HttpGet("all")]
    public async Task<ActionResult<IReadOnlyList<LeadDto>>> GetAllUnpaginated(
        [FromQuery] GetLeadsQueryDto query,
        CancellationToken cancellationToken)
    {
        var error = ValidateQuery(query, validatePaging: false);
        if (error is not null)
            return error;

        return Ok(await _services.GetAllAsync(query, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<LeadDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _services.GetByIdAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    public async Task<ActionResult<LeadDto>> Create(
        [FromBody] CreateLeadDto createLeadDto,
        CancellationToken cancellationToken)
    {
        var result = await _services.CreateAsync(createLeadDto, cancellationToken);

        if (!result.IsSuccess || result.Data is null)
            return MapError(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Data.Id }, result.Data);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<LeadDto>> Update(
        Guid id,
        [FromBody] UpdateLeadDto updateLeadDto,
        CancellationToken cancellationToken)
    {
        var result = await _services.UpdateAsync(id, updateLeadDto, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("{id:guid}/contact")]
    public async Task<ActionResult<LeadDto>> MarkContacted(
        Guid id,
        [FromBody] LeadNoteDto request,
        CancellationToken cancellationToken)
    {
        var result = await _services.MarkLeadContacted(
            id, request.Note, request.Version, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("{id:guid}/qualify")]
    public async Task<ActionResult<LeadDto>> Qualify(
        Guid id,
        [FromBody] LeadNoteDto request,
        CancellationToken cancellationToken)
    {
        var result = await _services.QualifyLeadAsync(
            id, request.Note, request.Version, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("{id:guid}/disqualify")]
    public async Task<ActionResult<LeadDto>> Disqualify(
        Guid id,
        [FromBody] DisqualifyLeadDto request,
        CancellationToken cancellationToken)
    {
        var result = await _services.DisqualifyLeadAsync(
            id, request.Reason, request.Version, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("{id:guid}/reopen")]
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
