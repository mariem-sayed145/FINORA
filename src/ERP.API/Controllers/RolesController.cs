using ERP.Application.DTOs.Identity;
using ERP.Application.Services.Interfaces.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ERP.Application.Common.Security;

namespace ERP.API.Controllers;

/// <summary>
/// Manages roles and the permissions granted to them.
/// </summary>
[ApiController]
[Route("api/v1/roles")]
[Authorize]
public class RolesController : ControllerBase
{
    private readonly IRoleService _roleService;

    public RolesController(IRoleService roleService)
    {
        _roleService = roleService;
    }

    /// <summary>Lists all roles.</summary>
    [HttpGet]
    [Authorize(Policy = "Identity.Roles.Read")]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _roleService.GetAllAsync(cancellationToken);
        return Ok(result);
    }

    /// <summary>Gets a role by id.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = "Identity.Roles.Read")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _roleService.GetByIdAsync(id, cancellationToken);
        return result.IsFailure ? NotFound(new { error = result.Error }) : Ok(result.Data);
    }

    /// <summary>Creates a custom role.</summary>
    [HttpPost]
    [Authorize(Policy = "Identity.Roles.Manage")]
    public async Task<IActionResult> Create(
        [FromBody] CreateRoleRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _roleService.CreateAsync(request, cancellationToken);
        if (result.IsFailure)
            return BadRequest(new { error = result.Error });

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    /// <summary>Updates a role's name and description.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Identity.Roles.Manage")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateRoleRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _roleService.UpdateAsync(id, request, cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : Ok(result.Data);
    }

    /// <summary>Replaces the full set of permissions granted to a role.</summary>
    [HttpPut("{id:guid}/permissions")]
    [Authorize(Policy = "Identity.Permissions.Assign")]
    public async Task<IActionResult> ReplacePermissions(
        Guid id,
        [FromBody] AssignPermissionsRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _roleService.ReplacePermissionsAsync(id, request, cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : Ok(result.Data);
    }
}