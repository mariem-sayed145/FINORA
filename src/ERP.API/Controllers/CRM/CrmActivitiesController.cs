using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.CRM;
using ERP.Application.Services.Interfaces.CRM;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ERP.Application.Common.Security;

namespace ERP.API.Controllers.CRM;

/// <summary>
/// Logs and reads CRM activities.
/// </summary>
[ApiController]
[Route("api/v1/crm-activities")]
[Authorize]
public sealed class CrmActivitiesController : ControllerBase
{
    private static readonly string[] EntityTypes = ["Lead", "Opportunity", "Client"];
    private const string SupportedSort = "createdAt";
    private readonly ICrmActivityServices _services;

    public CrmActivitiesController(ICrmActivityServices services) => _services = services;

    /// <summary>Logs a CRM activity against a CRM record.</summary>
    [HttpPost]
    [Authorize(Policy = Permissions.Crm.ActivitiesCreate)]
    public async Task<ActionResult<CrmActivityDto>> Create(
        [FromBody] CreateCrmActivityDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.CreateAsync(dto, cancellationToken);
        if (!result.IsSuccess || result.Data is null)
            return result.Error switch
            {
                CrmActivityErrors.ParentNotFound => NotFound(result),
                _ => BadRequest(result)
            };

        return StatusCode(StatusCodes.Status201Created, result.Data);
    }

    /// <summary>Lists CRM activities with filtering and paging.</summary>
    [HttpGet]
    [Authorize(Policy = Permissions.Crm.ActivitiesRead)]
    public async Task<ActionResult<PaginatedList<CrmActivityDto>>> GetAll(
        [FromQuery] GetCrmActivitiesQueryDto query,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateQuery(query);
        if (validationError is not null)
            return validationError;

        return Ok(await _services.GetAllAsync(query, cancellationToken));
    }

    /// <summary>Gets a CRM activity by id.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.Crm.ActivitiesRead)]
    public async Task<ActionResult<CrmActivityDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetByIdAsync(id, cancellationToken);
        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        return result.Error == CrmActivityErrors.NotFound
            ? NotFound(result)
            : BadRequest(result);
    }

    private BadRequestObjectResult? ValidateQuery(GetCrmActivitiesQueryDto query)
    {
        if (query.PageNumber < 1)
            return BadRequest("PageNumber must be greater than zero.");
        if (query.PageSize is < 1 or > GetCrmActivitiesQueryDto.MaximumPageSize)
            return BadRequest($"PageSize must be between 1 and {GetCrmActivitiesQueryDto.MaximumPageSize}.");
        if (!string.Equals(query.SortBy, SupportedSort, StringComparison.OrdinalIgnoreCase))
            return BadRequest($"SortBy must be {SupportedSort}.");
        if (!string.IsNullOrWhiteSpace(query.EntityType) &&
            !EntityTypes.Contains(query.EntityType, StringComparer.OrdinalIgnoreCase))
            return BadRequest($"EntityType must be one of: {string.Join(", ", EntityTypes)}.");
        if ((query.EntityType is not null) != query.EntityId.HasValue)
            return BadRequest("EntityType and EntityId must be supplied together.");
        if (query.From.HasValue && query.To.HasValue && query.From.Value > query.To.Value)
            return BadRequest("From cannot be later than To.");

        return null;
    }
}
