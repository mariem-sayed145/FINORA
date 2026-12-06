using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.DTOs.CRM;
using ERP.Application.Services.Interfaces.CRM;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ERP.Application.Common.Security;

namespace ERP.API.Controllers.CRM;

/// <summary>
/// Manages the sales pipeline: opportunities, stage moves, win/lose and conversion to a client.
/// </summary>
[ApiController]
[Route("api/v1/opportunities")]
[Authorize]
public class OpportunitiesController : ControllerBase
{
    private static readonly string[] AllowedSortValues =
    [
        "name",
        "expectedValue",
        "createdAt",
        "stage"
    ];
    private readonly IOpportunityServices _services;

    public OpportunitiesController(IOpportunityServices  services)
    {
        _services = services;
    }

    /// <summary>Lists opportunities with filtering and paging.</summary>
    [HttpGet]
    [Authorize(Policy = Permissions.Crm.OpportunitiesRead)]
    public async Task<ActionResult<PaginatedList<OpportunityDto>>> 
        GetAll(
           [FromQuery] GetOpportunitiesQueryDto query,
        CancellationToken cancellationToken)
    {
        if (query.PageNumber < 1)
            return BadRequest("PageNumber must be greater than zero.");

        if (query.PageSize < 1 || query.PageSize > GetOpportunitiesQueryDto.MaximumPageSize)
        {
            return BadRequest($"PageSize must be between 1 and {GetOpportunitiesQueryDto.MaximumPageSize}.");
        }

        if (!string.IsNullOrWhiteSpace(query.SortBy) && !AllowedSortValues.Contains(query.SortBy,
                StringComparer.OrdinalIgnoreCase))
        {
            return BadRequest($"SortBy must be one of: {string.Join(", ", AllowedSortValues)}.");
        }

        if (query.MinValue.HasValue && query.MaxValue.HasValue &&
            query.MinValue.Value > query.MaxValue.Value)
        {
            return BadRequest("MinValue cannot be greater than MaxValue.");
        }

        var result = 
            await _services.GetAllAsync(query,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>Gets an opportunity by id.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.Crm.OpportunitiesRead)]
    public async Task<ActionResult<OpportunityDto>> 
        GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await _services.GetByIdAsync(id, cancellationToken);
        
        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        return result.Error switch
        {
            OpportunityErrors.NotFound => NotFound(result),
            _ => BadRequest(result)
        };
    }
    
    /// <summary>Creates an opportunity from a qualified lead.</summary>
    [HttpPost]
    [Authorize(Policy = Permissions.Crm.OpportunitiesCreate)]
    public async Task<ActionResult<OpportunityDto>> Create(
        [FromBody] CreateOpportunityDto createOpportunityDto,
        CancellationToken cancellationToken
    )
    {
        var opportunities = await _services.CreateAsync(createOpportunityDto, cancellationToken);
        
        if (!opportunities.IsSuccess || opportunities.Data is null)
        {
            return opportunities.Error switch
            {
                OpportunityErrors.LeadNotFound or
                    OpportunityErrors.ServiceNotFound => NotFound(opportunities),
                OpportunityErrors.LeadNotQualified => UnprocessableEntity(opportunities),
                _ => BadRequest(opportunities)
            };
        }

        return Created($"/api/v1/opportunities/{opportunities.Data.Id}",
            opportunities.Data);
    }
    
    /// <summary>Updates an opportunity.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.Crm.OpportunitiesUpdate)]
    public async Task<ActionResult<OpportunityDto>> Update(Guid id, [FromBody] UpdateOpportunityDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.UpdateAsync(id, dto,
            cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        return result.Error switch
        {
            OpportunityErrors.NotFound or OpportunityErrors.ServiceNotFound => NotFound(result),
            OpportunityErrors.VersionConflict => Conflict(result),
            OpportunityErrors.InvalidTransition => UnprocessableEntity(result),
            _ => BadRequest(result)
        };
    }
    /// <summary>Moves an opportunity to another pipeline stage.</summary>
    [HttpPost("{id:guid}/stage")]
    [Authorize(Policy = Permissions.Crm.OpportunitiesChangeStage)]
    public async Task<ActionResult<OpportunityDto>> MoveStage(
        Guid id,
        [FromBody] MoveOpportunityStageDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.MoveStageAsync(
            id,
            dto,
            cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        return result.Error switch
        {
            OpportunityErrors.NotFound => NotFound(result),
            OpportunityErrors.VersionConflict => Conflict(result),
            OpportunityErrors.InvalidTransition => UnprocessableEntity(result),
            OpportunityErrors.InvalidStage => BadRequest(result),
            OpportunityErrors.InvalidVersion => BadRequest(result),
            _ => BadRequest(result)
        };
    }
    /// <summary>Marks an opportunity as won.</summary>
    [HttpPost("{id:guid}/win")]
    [Authorize(Policy = Permissions.Crm.OpportunitiesChangeStage)]
    public async Task<ActionResult<OpportunityDto>> MarkWon(
        Guid id,
        [FromBody] OpportunityVersionDto request,
        CancellationToken cancellationToken)
    {
        var result = await _services.MarkWonAsync(
            id,
            request.Version,
            cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        return result.Error switch
        {
            OpportunityErrors.NotFound => NotFound(result),
            OpportunityErrors.VersionConflict => Conflict(result),
            OpportunityErrors.InvalidTransition => UnprocessableEntity(result),
            OpportunityErrors.WonRequirementsNotMet =>
                UnprocessableEntity(result),
            _ => BadRequest(result)
        };
    }
    /// <summary>Marks an opportunity as lost (a reason is required).</summary>
    [HttpPost("{id:guid}/lose")]
    [Authorize(Policy = Permissions.Crm.OpportunitiesChangeStage)]
    public async Task<ActionResult<OpportunityDto>> MarkLost(
        Guid id,
        [FromBody] LoseOpportunityDto request,
        CancellationToken cancellationToken)
    {
        var result = await _services.MarkLostAsync(
            id,
            request.Reason,
            request.Version,
            cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        return result.Error switch
        {
            OpportunityErrors.NotFound => NotFound(result),
            OpportunityErrors.VersionConflict => Conflict(result),
            OpportunityErrors.InvalidTransition => UnprocessableEntity(result),
            OpportunityErrors.InvalidVersion => BadRequest(result),
            "LOST_REASON_REQUIRED" => BadRequest(result),
            _ => BadRequest(result)
        };
    }
    /// <summary>Finds existing clients that match the opportunity, to avoid duplicates before conversion.</summary>
    [HttpGet("{id:guid}/client-matches")]
    [Authorize(Policy = Permissions.Crm.OpportunitiesRead)]
    public async Task<ActionResult<IReadOnlyList<ClientMatchDto>>>
        GetClientMatches(
            Guid id,
            CancellationToken cancellationToken)
    {
        var result = await _services.GetClientMatchesAsync(
            id,
            cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        return result.Error switch
        {
            OpportunityErrors.NotFound => NotFound(result),
            _ => BadRequest(result)
        };
    }

    /// <summary>Converts a won opportunity into a client.</summary>
    [HttpPost("{id:guid}/convert-to-client")]
    [Authorize(Policy = Permissions.Crm.OpportunitiesConvert)]
    public async Task<ActionResult<ConversionResultDto>> ConvertToClient(
        Guid id,
        [FromBody] ConvertOpportunityDto request,
        CancellationToken cancellationToken)
    {
        var result = await _services.ConvertToClientAsync(
            id,
            request,
            cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return StatusCode(StatusCodes.Status201Created, result.Data);

        return result.Error switch
        {
            OpportunityErrors.NotFound or
            OpportunityErrors.ClientNotFound => NotFound(result),

            OpportunityErrors.AlreadyConverted or
            OpportunityErrors.DuplicateClient or
            OpportunityErrors.VersionConflict => Conflict(result),

            OpportunityErrors.InvalidTransition => UnprocessableEntity(result),

            _ => BadRequest(result)
        };
    }
}
