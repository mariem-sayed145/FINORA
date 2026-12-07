using ERP.Application.Abstractions.Identity;
using ERP.Application.Services.Interfaces.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers;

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

    [HttpGet]
    [Authorize(Policy = PermissionConstants.Identity.PermissionsRead)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? module,
        CancellationToken cancellationToken)
    {
        var result = await _permissionService.GetAllAsync(module, cancellationToken);
        return Ok(result);
    }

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