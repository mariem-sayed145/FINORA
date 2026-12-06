using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Services;
using ERP.Application.Services.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ERP.Application.Common.Security;

namespace ERP.API.Controllers.Services;

/// <summary>
/// Manages the catalog of services the company sells.
/// </summary>
[ApiController]
[Route("api/v1/services")]
[Authorize]
public sealed class ServicesController : ControllerBase
{
    private static readonly string[] AllowedSortValues = ["name", "code"];
    private static readonly string[] AllowedStatuses = ["active", "inactive"];

    private readonly IServiceServices _services;

    public ServicesController(IServiceServices services)
    {
        _services = services;
    }

    /// <summary>Lists catalog services with filtering and paging.</summary>
    [HttpGet]
    [Authorize(Policy = Permissions.Contracts.ServicesRead)]
    public async Task<ActionResult<PaginatedList<ServiceDto>>> GetAll(
        [FromQuery] GetServicesQueryDto query,
        CancellationToken cancellationToken)
    {
        if (query.PageNumber < 1)
            return BadRequest("PageNumber must be greater than zero.");

        if (query.PageSize is < 1 or > GetServicesQueryDto.MaximumPageSize)
        {
            return BadRequest(
                $"PageSize must be between 1 and {GetServicesQueryDto.MaximumPageSize}.");
        }

        if (!AllowedSortValues.Contains(
                query.SortBy,
                StringComparer.OrdinalIgnoreCase))
        {
            return BadRequest($"SortBy must be one of: {string.Join(", ", AllowedSortValues)}.");
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && !AllowedStatuses.Contains(
                query.Status,
                StringComparer.OrdinalIgnoreCase))
        {
            return BadRequest($"Status must be one of: {string.Join(", ", AllowedStatuses)}.");
        }

        var result = await _services.GetAllAsync(query, cancellationToken);
        return Ok(result);
    }
    
    /// <summary>Creates a catalog service.</summary>
    [HttpPost]
    [Authorize(Policy = Permissions.Contracts.ServicesCreate)]
    public async Task<ActionResult<ServiceDto>> Create(
        [FromBody] CreateServiceDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.CreateAsync(dto, cancellationToken);

        if (!result.IsSuccess || result.Data is null)
            return MapError(result);

        return Created($"/api/v1/services/{result.Data.Id}", result.Data);
    }

    /// <summary>Gets a catalog service by id.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.Contracts.ServicesRead)]
    public async Task<ActionResult<ServiceDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetByIdAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Updates a catalog service.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.Contracts.ServicesUpdate)]
    public async Task<ActionResult<ServiceDto>> Update(
        Guid id,
        [FromBody] UpdateServiceDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.UpdateAsync(id, dto, cancellationToken);
        return ToActionResult(result);
    }
    
    /// <summary>Activates a catalog service.</summary>
    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = Permissions.Contracts.ServicesActivate)]
    public async Task<ActionResult<ServiceDto>> Activate(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _services.ActivateAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Deactivates a catalog service.</summary>
    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = Permissions.Contracts.ServicesActivate)]
    public async Task<ActionResult<ServiceDto>> Deactivate(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _services.DeactivateAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    private ActionResult<ServiceDto> ToActionResult(GenericResult<ServiceDto> result) =>
        result.IsSuccess && result.Data is not null ? Ok(result.Data) : MapError(result);

    private ActionResult<ServiceDto> MapError(GenericResult<ServiceDto> result) =>
        result.Error switch
        {
            ServiceErrors.NotFound => NotFound(result),
            ServiceErrors.DuplicateCode or
            ServiceErrors.DuplicateName or
            ServiceErrors.VersionConflict => Conflict(result),
            _ => BadRequest(result)
        };
}
