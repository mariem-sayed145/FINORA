using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.CRM;
using ERP.Application.Services.Interfaces.CRM;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.CRM;

/// <summary>Manages CRM client records and their activation state.</summary>
[ApiController]
[Route("api/v1/clients")]
[Authorize]
public sealed class ClientsController : ControllerBase
{
    private static readonly string[] AllowedSortValues = ["name", "createdAt"];
    private static readonly string[] AllowedStatuses = ["active", "inactive"];
    private readonly IClientServices _services;

    public ClientsController(IClientServices services) => _services = services;

    /// <summary>Lists client records using the supported filters, sorting, and pagination.</summary>
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Crm.ClientsRead)]
    public async Task<ActionResult<PaginatedList<ClientDto>>> GetAll(
        [FromQuery] GetClientsQueryDto query,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateListQuery(query);
        if (validationError is not null)
            return validationError;

        return Ok(await _services.GetAllAsync(query, cancellationToken));
    }

    /// <summary>Creates a client from the supplied request.</summary>
    [HttpPost]
    [Authorize(Policy = PermissionConstants.Crm.ClientsCreate)]
    public async Task<ActionResult<ClientDto>> Create(
        [FromBody] CreateClientDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.CreateAsync(dto, cancellationToken);
        if (!result.IsSuccess || result.Data is null)
            return MapClientError(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Data.Id }, result.Data);
    }

    /// <summary>Returns one client by its identifier.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Crm.ClientsRead)]
    public async Task<ActionResult<ClientDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetByIdAsync(id, cancellationToken);
        return ToClientResult(result);
    }

    /// <summary>Updates the specified client.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Crm.ClientsUpdate)]
    public async Task<ActionResult<ClientDto>> Update(
        Guid id,
        [FromBody] UpdateClientDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.UpdateAsync(id, dto, cancellationToken);
        return ToClientResult(result);
    }

    /// <summary>Activates the specified client.</summary>
    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = PermissionConstants.Crm.ClientsActivate)]
    public async Task<ActionResult<ClientDto>> Activate(
        Guid id,
        CancellationToken cancellationToken) =>
        ToClientResult(await _services.ActivateAsync(id, cancellationToken));

    /// <summary>Deactivates the specified client.</summary>
    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = PermissionConstants.Crm.ClientsActivate)]
    public async Task<ActionResult<ClientDto>> Deactivate(
        Guid id,
        CancellationToken cancellationToken) =>
        ToClientResult(await _services.DeactivateAsync(id, cancellationToken));

    /// <summary>Deletes the specified client when its lifecycle rules allow it.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Crm.ClientsDelete)]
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
