using ERP.Application.Common.Errors;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Services;
using ERP.Application.Services.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ERP.Application.Common.Security;

namespace ERP.API.Controllers.Services;

/// <summary>
/// Manages the services contracted under a specific contract.
/// </summary>
[ApiController]
[Route("api/v1/contracts/{contractId:guid}/services")]
[Authorize]
public sealed class ContractServicesController : ControllerBase
{
    private readonly IServiceContractServices _services;

    public ContractServicesController(IServiceContractServices services) => _services = services;

    /// <summary>Lists the services on a contract.</summary>
    [HttpGet]
    [Authorize(Policy = Permissions.Contracts.ContractedServicesRead)]
    public async Task<ActionResult<IReadOnlyList<ContractedServiceDto>>> GetAll(
        Guid contractId,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetAllAsync(contractId, cancellationToken);
        return result.IsSuccess && result.Data is not null
            ? Ok(result.Data)
            : MapError(result);
    }

    /// <summary>Adds a service to a contract.</summary>
    [HttpPost]
    [Authorize(Policy = Permissions.Contracts.ContractedServicesManage)]
    public async Task<ActionResult<ContractedServiceDto>> Create(
        Guid contractId,
        [FromBody] CreateContractedServiceDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.CreateAsync(contractId, dto, cancellationToken);
        if (!result.IsSuccess || result.Data is null)
            return MapError(result);

        return CreatedAtAction(
            nameof(GetById),
            new { contractId, contractedServiceId = result.Data.Id },
            result.Data);
    }

    /// <summary>Gets a contracted service.</summary>
    [HttpGet("{contractedServiceId:guid}")]
    [Authorize(Policy = Permissions.Contracts.ContractedServicesRead)]
    public async Task<ActionResult<ContractedServiceDto>> GetById(
        Guid contractId,
        Guid contractedServiceId,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetByIdAsync(
            contractId, contractedServiceId, cancellationToken);
        return result.IsSuccess && result.Data is not null
            ? Ok(result.Data)
            : MapError(result);
    }

    /// <summary>Updates a contracted service.</summary>
    [HttpPut("{contractedServiceId:guid}")]
    [Authorize(Policy = Permissions.Contracts.ContractedServicesManage)]
    public async Task<ActionResult<ContractedServiceDto>> Update(
        Guid contractId,
        Guid contractedServiceId,
        [FromBody] UpdateContractedServiceDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.UpdateAsync(
            contractId, contractedServiceId, dto, cancellationToken);
        return result.IsSuccess && result.Data is not null
            ? Ok(result.Data)
            : MapError(result);
    }

    /// <summary>Removes a contracted service from a contract.</summary>
    [HttpDelete("{contractedServiceId:guid}")]
    [Authorize(Policy = Permissions.Contracts.ContractedServicesManage)]
    public async Task<IActionResult> Delete(
        Guid contractId,
        Guid contractedServiceId,
        CancellationToken cancellationToken)
    {
        var result = await _services.DeleteAsync(
            contractId, contractedServiceId, cancellationToken);
        if (result.IsSuccess)
            return NoContent();

        return result.Error switch
        {
            ContractErrors.NotFound or
            ContractErrors.ContractedServiceNotFound => NotFound(result),
            ContractErrors.InvalidTransition => UnprocessableEntity(result),
            _ => BadRequest(result)
        };
    }

    /// <summary>Cancels a contracted service.</summary>
    [HttpPost("{contractedServiceId:guid}/cancel")]
    [Authorize(Policy = Permissions.Contracts.ContractedServicesManage)]
    public async Task<ActionResult<ContractedServiceDto>> Cancel(
        Guid contractId,
        Guid contractedServiceId,
        [FromBody] CancelContractedServiceDto request,
        CancellationToken cancellationToken)
    {
        var result = await _services.CancelAsync(
            contractId, contractedServiceId, request, cancellationToken);
        return result.IsSuccess && result.Data is not null
            ? Ok(result.Data)
            : MapError(result);
    }

    private ActionResult<ContractedServiceDto> MapError(
        GenericResult<ContractedServiceDto> result) => result.Error switch
    {
        ContractErrors.NotFound or
        ContractErrors.ServiceNotFound or
        ContractErrors.ContractedServiceNotFound => NotFound(result),

        ContractErrors.ContractedServiceAlreadyExists or
        ContractErrors.VersionConflict or
        ContractErrors.OpenAssignmentsExist => Conflict(result),

        ContractErrors.InvalidTransition or
        ContractErrors.ServiceInactive => UnprocessableEntity(result),

        _ => BadRequest(result)
    };

    private ActionResult<IReadOnlyList<ContractedServiceDto>> MapError(
        GenericResult<IReadOnlyList<ContractedServiceDto>> result) => result.Error switch
    {
        ContractErrors.NotFound => NotFound(result),
        _ => BadRequest(result)
    };
}
