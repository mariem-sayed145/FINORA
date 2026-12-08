using ERP.Application.Abstractions.Identity;
using ERP.Application.Services.Interfaces.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers;

/// <summary>Lists the permission catalog and permissions assigned to roles.</summary>
[ApiController]
[Route("api/v1/permissions")]
[Authorize]
public class PermissionsController : ControllerBase
{
    private readonly IPermissionService _permissionService;

    public PermissionsController(IPermissionService permissionService)
    {
        _permissionService = permissionService;
    }

    /// <summary>Returns the permission catalog used to authorize application operations.</summary>
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Identity.PermissionsRead)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? module,
        CancellationToken cancellationToken)
    {
        var result = await _permissionService.GetAllAsync(module, cancellationToken);
        return Ok(result);
    }

    /// <summary>Returns the permissions assigned to the specified role.</summary>
    [HttpGet("by-role/{roleId:guid}")]
    [Authorize(Policy = PermissionConstants.Identity.PermissionsRead)]
    public async Task<IActionResult> GetByRole(
        Guid roleId,
        CancellationToken cancellationToken)
    {
        var result = await _permissionService.GetByRoleIdAsync(roleId, cancellationToken);
        return Ok(result);
    }
}
