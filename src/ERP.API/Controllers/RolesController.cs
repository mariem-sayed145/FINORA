using ERP.Application.Abstractions.Identity;
using ERP.Application.DTOs.Identity;
using ERP.Application.Services.Interfaces.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers;

/// <summary>Manages roles and replaces the permissions assigned to a role.</summary>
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

    /// <summary>Returns the available roles for user and permission management.</summary>
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Identity.RolesRead)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _roleService.GetAllAsync(cancellationToken);
        return Ok(result);
    }

    /// <summary>Returns one role by its identifier.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Identity.RolesRead)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _roleService.GetByIdAsync(id, cancellationToken);
        return result.IsFailure ? NotFound(new { error = result.Error }) : Ok(result.Data);
    }

    /// <summary>Creates a role from the supplied request.</summary>
    [HttpPost]
    [Authorize(Policy = PermissionConstants.Identity.RolesManage)]
    public async Task<IActionResult> Create(
        [FromBody] CreateRoleRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _roleService.CreateAsync(request, cancellationToken);
        if (result.IsFailure)
            return BadRequest(new { error = result.Error });

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    /// <summary>Updates the specified role.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Identity.RolesManage)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateRoleRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _roleService.UpdateAsync(id, request, cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : Ok(result.Data);
    }

    /// <summary>Replaces the complete permission set assigned to the specified role.</summary>
    [HttpPut("{id:guid}/permissions")]
    [Authorize(Policy = PermissionConstants.Identity.PermissionsAssign)]
    public async Task<IActionResult> ReplacePermissions(
        Guid id,
        [FromBody] AssignPermissionsRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _roleService.ReplacePermissionsAsync(id, request, cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : Ok(result.Data);
    }
}
