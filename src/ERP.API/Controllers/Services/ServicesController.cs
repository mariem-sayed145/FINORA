using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Services;
using ERP.Application.Services.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.Services;

/// <summary>Manages the reusable service catalog.</summary>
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

    /// <summary>Lists service records using the supported filters, sorting, and pagination.</summary>
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Services.CatalogRead)]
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
    
    /// <summary>Creates a service from the supplied request.</summary>
    [HttpPost]
    [Authorize(Policy = PermissionConstants.Services.CatalogCreate)]
    public async Task<ActionResult<ServiceDto>> Create(
        [FromBody] CreateServiceDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.CreateAsync(dto, cancellationToken);

        if (!result.IsSuccess || result.Data is null)
            return MapError(result);

        return Created($"/api/v1/services/{result.Data.Id}", result.Data);
    }

    /// <summary>Returns one service by its identifier.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Services.CatalogRead)]
    public async Task<ActionResult<ServiceDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetByIdAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Updates the specified service.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Services.CatalogUpdate)]
    public async Task<ActionResult<ServiceDto>> Update(
        Guid id,
        [FromBody] UpdateServiceDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.UpdateAsync(id, dto, cancellationToken);
        return ToActionResult(result);
    }
    
    /// <summary>Activates the specified service.</summary>
    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = PermissionConstants.Services.CatalogActivate)]
    public async Task<ActionResult<ServiceDto>> Activate(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _services.ActivateAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Deactivates the specified service.</summary>
    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = PermissionConstants.Services.CatalogActivate)]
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
