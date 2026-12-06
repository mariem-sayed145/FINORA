using ERP.Application.Services.Interfaces.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ERP.Application.Common.Security;

namespace ERP.API.Controllers;

/// <summary>
/// Read-only catalog of the permissions that can be granted to roles.
/// </summary>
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

    /// <summary>Lists permissions, optionally filtered by module.</summary>
    [HttpGet]
    [Authorize(Policy = "Identity.Permissions.Read")]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? module,
        CancellationToken cancellationToken)
    {
        var result = await _permissionService.GetAllAsync(module, cancellationToken);
        return Ok(result);
    }

    /// <summary>Lists the permissions currently granted to a role.</summary>
    [HttpGet("by-role/{roleId:guid}")]
    [Authorize(Policy = "Identity.Permissions.Read")]
    public async Task<IActionResult> GetByRole(
        Guid roleId,
        CancellationToken cancellationToken)
    {
        var result = await _permissionService.GetByRoleIdAsync(roleId, cancellationToken);
        return Ok(result);
    }
}