using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Services;
using ERP.Application.Services.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.Services;

/// <summary>Manages contracts, contract lifecycle transitions, and change history.</summary>
[ApiController]
[Route("api/v1/contracts")]
[Authorize]
public sealed class ContractsController : ControllerBase
{
    private static readonly string[] AllowedSortValues =
    ["contractNumber", "startDate", "endDate", "value", "createdAt"];

    private readonly IContractServices _services;

    public ContractsController(IContractServices services) => _services = services;

    /// <summary>Lists contract records using the supported filters, sorting, and pagination.</summary>
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Services.ContractsRead)]
    public async Task<ActionResult<PaginatedList<ContractDto>>> GetAll(
        [FromQuery] GetContractsQueryDto query,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateQuery(query);
        if (validationError is not null)
            return validationError;

        return Ok(await _services.GetAllAsync(query, cancellationToken));
    }

    /// <summary>Creates a contract from the supplied request.</summary>
    [HttpPost]
    [Authorize(Policy = PermissionConstants.Services.ContractsCreate)]
    public async Task<ActionResult<ContractDto>> Create(
        [FromBody] CreateContractDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.CreateAsync(dto, cancellationToken);
        if (!result.IsSuccess || result.Data is null)
            return MapError(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Data.Id }, result.Data);
    }

    /// <summary>Returns one contract by its identifier.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Services.ContractsRead)]
    public async Task<ActionResult<ContractDto>> GetById(
        Guid id,
        CancellationToken cancellationToken) =>
        ToActionResult(await _services.GetByIdAsync(id, cancellationToken));

    /// <summary>Updates the specified contract.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Services.ContractsUpdate)]
    public async Task<ActionResult<ContractDto>> Update(
        Guid id,
        [FromBody] UpdateContractDto dto,
        CancellationToken cancellationToken) =>
        ToActionResult(await _services.UpdateAsync(id, dto, cancellationToken));
    
    /// <summary>Activates the specified contract.</summary>
    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = PermissionConstants.Services.ContractsActivate)]
    public async Task<ActionResult<ContractDto>> Activate(
        Guid id,
        [FromBody] ContractVersionDto request,
        CancellationToken cancellationToken)
    {
        var result = await _services.ActivateAsync(
            id,
            request.Version,
            cancellationToken);

        return ToActionResult(result);
    }
    
    /// <summary>Suspends an active contract using the supplied version for concurrency control.</summary>
    [HttpPost("{id:guid}/suspend")]
    [Authorize(Policy = PermissionConstants.Services.ContractsSuspend)]
    public async Task<ActionResult<ContractDto>> Suspend(
        Guid id,
        [FromBody] ChangeContractStatusDto request,
        CancellationToken cancellationToken) =>
        ToActionResult(
            await _services.SuspendAsync(id, request, cancellationToken));

    /// <summary>Resumes a suspended contract using the supplied version for concurrency control.</summary>
    [HttpPost("{id:guid}/resume")]
    [Authorize(Policy = PermissionConstants.Services.ContractsSuspend)]
    public async Task<ActionResult<ContractDto>> Resume(
        Guid id,
        [FromBody] ChangeContractStatusDto request,
        CancellationToken cancellationToken) =>
        ToActionResult(
            await _services.ResumeAsync(id, request, cancellationToken));

    /// <summary>Completes an active contract when its lifecycle rules allow completion.</summary>
    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = PermissionConstants.Services.ContractsComplete)]
    public async Task<ActionResult<ContractDto>> Complete(
        Guid id,
        [FromBody] ChangeContractStatusDto request,
        CancellationToken cancellationToken) =>
        ToActionResult(
            await _services.CompleteAsync(id, request, cancellationToken));

    /// <summary>Terminates the contract with a reason using the supplied version for concurrency control.</summary>
    [HttpPost("{id:guid}/terminate")]
    [Authorize(Policy = PermissionConstants.Services.ContractsTerminate)]
    public async Task<ActionResult<ContractDto>> Terminate(
        Guid id,
        [FromBody] TerminateContractDto request,
        CancellationToken cancellationToken) =>
        ToActionResult(
            await _services.TerminateAsync(id, request, cancellationToken));

    /// <summary>Returns the lifecycle change history for the specified contract.</summary>
    [HttpGet("{id:guid}/history")]
    [Authorize(Policy = PermissionConstants.Services.ContractsRead)]
    public async Task<ActionResult<PaginatedList<ContractChangeDto>>> GetHistory(
        Guid id,
        [FromQuery] GetContractHistoryQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetHistoryAsync(id, query, cancellationToken);
        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        return result.Error switch
        {
            ContractErrors.NotFound => NotFound(result),
            ContractErrors.InvalidHistoryRange => BadRequest(result),
            _ => BadRequest(result)
        };
    }

    private BadRequestObjectResult? ValidateQuery(GetContractsQueryDto query)
    {
        if (query.PageNumber < 1)
            return BadRequest("PageNumber must be greater than zero.");
        if (query.PageSize is < 1 or > GetContractsQueryDto.MaximumPageSize)
            return BadRequest($"PageSize must be between 1 and {GetContractsQueryDto.MaximumPageSize}.");
        if (!AllowedSortValues.Contains(query.SortBy, StringComparer.OrdinalIgnoreCase))
            return BadRequest($"SortBy must be one of: {string.Join(", ", AllowedSortValues)}.");
        if (query.StartFrom.HasValue && query.StartTo.HasValue &&
            query.StartFrom.Value > query.StartTo.Value)
            return BadRequest("StartFrom cannot be later than StartTo.");
        if (query.EndFrom.HasValue && query.EndTo.HasValue &&
            query.EndFrom.Value > query.EndTo.Value)
            return BadRequest("EndFrom cannot be later than EndTo.");

        return null;
    }

    private ActionResult<ContractDto> ToActionResult(GenericResult<ContractDto> result) =>
        result.IsSuccess && result.Data is not null
            ? Ok(result.Data)
            : MapError(result);

    private ActionResult<ContractDto> MapError(GenericResult<ContractDto> result) =>
        result.Error switch
        {
            ContractErrors.NotFound or
            ContractErrors.ClientNotFound or
            ContractErrors.ServiceNotFound => NotFound(result),

            ContractErrors.VersionConflict => Conflict(result),

            ContractErrors.ClientInactive or
            ContractErrors.ServiceInactive or
            ContractErrors.InvalidDates or
            ContractErrors.InvalidTransition or
            ContractErrors.DuplicateContractService or
            ContractErrors.ServicesRequired => UnprocessableEntity(result),

            _ => BadRequest(result)
        };
}
