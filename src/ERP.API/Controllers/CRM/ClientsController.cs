using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.CRM;
using ERP.Application.Services.Interfaces.CRM;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.CRM;

[ApiController]
[Route("api/v1/clients")]
public sealed class ClientsController : ControllerBase
{
    private static readonly string[] AllowedSortValues = ["name", "createdAt"];
    private static readonly string[] AllowedStatuses = ["active", "inactive"];
    private readonly IClientServices _services;

    public ClientsController(IClientServices services) => _services = services;

    [HttpGet]
    public async Task<ActionResult<PaginatedList<ClientDto>>> GetAll(
        [FromQuery] GetClientsQueryDto query,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateListQuery(query);
        if (validationError is not null)
            return validationError;

        return Ok(await _services.GetAllAsync(query, cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<ClientDto>> Create(
        [FromBody] CreateClientDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.CreateAsync(dto, cancellationToken);
        if (!result.IsSuccess || result.Data is null)
            return MapClientError(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Data.Id }, result.Data);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ClientDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetByIdAsync(id, cancellationToken);
        return ToClientResult(result);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ClientDto>> Update(
        Guid id,
        [FromBody] UpdateClientDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.UpdateAsync(id, dto, cancellationToken);
        return ToClientResult(result);
    }

    [HttpPost("{id:guid}/activate")]
    public async Task<ActionResult<ClientDto>> Activate(
        Guid id,
        CancellationToken cancellationToken) =>
        ToClientResult(await _services.ActivateAsync(id, cancellationToken));

    [HttpPost("{id:guid}/deactivate")]
    public async Task<ActionResult<ClientDto>> Deactivate(
        Guid id,
        CancellationToken cancellationToken) =>
        ToClientResult(await _services.DeactivateAsync(id, cancellationToken));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _services.DeleteAsync(id, cancellationToken);
        if (result.IsSuccess)
            return NoContent();

        return result.Error switch
        {
            ClientErrors.NotFound => NotFound(result),
            ClientErrors.VersionConflict => Conflict(result),
            ClientErrors.HasHistory => Conflict(new
            {
                details = new[] { new { code = result.Error } }
            }),
            _ => BadRequest(result)
        };
    }

    private BadRequestObjectResult? ValidateListQuery(GetClientsQueryDto query)
    {
        if (query.PageNumber < 1)
            return BadRequest("PageNumber must be greater than zero.");
        if (query.PageSize is < 1 or > GetClientsQueryDto.MaximumPageSize)
            return BadRequest($"PageSize must be between 1 and {GetClientsQueryDto.MaximumPageSize}.");
        if (!string.IsNullOrWhiteSpace(query.SortBy) &&
            !AllowedSortValues.Contains(query.SortBy, StringComparer.OrdinalIgnoreCase))
            return BadRequest($"SortBy must be one of: {string.Join(", ", AllowedSortValues)}.");
        if (!string.IsNullOrWhiteSpace(query.Status) &&
            !AllowedStatuses.Contains(query.Status, StringComparer.OrdinalIgnoreCase))
            return BadRequest($"Status must be one of: {string.Join(", ", AllowedStatuses)}.");
        if (query.CreatedFrom.HasValue && query.CreatedTo.HasValue &&
            query.CreatedFrom.Value > query.CreatedTo.Value)
            return BadRequest("CreatedFrom cannot be later than CreatedTo.");

        return null;
    }

    private ActionResult<ClientDto> ToClientResult(GenericResult<ClientDto> result) =>
        result.IsSuccess && result.Data is not null
            ? Ok(result.Data)
            : MapClientError(result);

    private ActionResult<ClientDto> MapClientError(GenericResult<ClientDto> result) =>
        result.Error switch
        {
            ClientErrors.NotFound or
            ClientErrors.OriginOpportunityNotFound => NotFound(result),
            ClientErrors.Duplicate or
            ClientErrors.OriginOpportunityAlreadyConverted or
            ClientErrors.VersionConflict => Conflict(result),
            ClientErrors.OriginOpportunityNotWon => UnprocessableEntity(result),
            _ => BadRequest(result)
        };
}
