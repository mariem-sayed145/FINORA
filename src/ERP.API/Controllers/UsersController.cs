using ERP.Application.Abstractions.Identity;
using ERP.Application.DTOs.Identity;
using ERP.Application.Services.Interfaces.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers;

/// <summary>Manages user accounts, activation, and role assignments.</summary>
[ApiController]
[Route("api/v1/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    /// <summary>Lists user account records using the supported filters, sorting, and pagination.</summary>
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Identity.UsersRead)]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetUsersQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _userService.GetAllAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>Returns one user account by its identifier.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Identity.UsersRead)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _userService.GetByIdAsync(id, cancellationToken);
        return result.IsFailure ? NotFound(new { error = result.Error }) : Ok(result.Data);
    }

    /// <summary>Creates a user account from the supplied request.</summary>
    [HttpPost]
    [Authorize(Policy = PermissionConstants.Identity.UsersCreate)]
    public async Task<IActionResult> Create(
        [FromBody] CreateUserRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _userService.CreateAsync(request, cancellationToken);
        if (result.IsFailure)
            return BadRequest(new { error = result.Error });

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    /// <summary>Updates the specified user account.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Identity.UsersUpdate)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateUserRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _userService.UpdateAsync(id, request, cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error == "User not found")
                return NotFound(new { error = result.Error });

            return BadRequest(new { error = result.Error });
        }

        return Ok(result.Data);
    }

    /// <summary>Deactivates the specified user account.</summary>
    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = PermissionConstants.Identity.UsersDeactivate)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        var result = await _userService.DeactivateAsync(id, cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : Ok();
    }

    /// <summary>Activates the specified user account.</summary>
    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = PermissionConstants.Identity.UsersUpdate)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        var result = await _userService.ActivateAsync(id, cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : Ok();
    }

    /// <summary>Replaces the roles assigned to the specified user account.</summary>
    [HttpPut("{id:guid}/roles")]
    [Authorize(Policy = PermissionConstants.Identity.UsersUpdate)]
    public async Task<IActionResult> AssignRoles(
        Guid id,
        [FromBody] AssignRolesRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _userService.AssignRolesAsync(id, request, cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : Ok(result.Data);
    }

    /// <summary>Lists the roles currently assigned to the specified user account.</summary>
    [HttpGet("{id:guid}/roles")]
    [Authorize(Policy = PermissionConstants.Identity.UsersRead)]
    public async Task<IActionResult> GetRoles(Guid id, CancellationToken cancellationToken)
    {
        var result = await _userService.GetUserRolesAsync(id, cancellationToken);
        return result.IsFailure ? NotFound(new { error = result.Error }) : Ok(result.Data);
    }

    /// <summary>Removes one role from a user while preserving the single-role and last-admin safeguards.</summary>
    [HttpDelete("{id:guid}/roles/{roleId:guid}")]
    [Authorize(Policy = PermissionConstants.Identity.UsersUpdate)]
    public async Task<IActionResult> RemoveRole(Guid id, Guid roleId, CancellationToken cancellationToken)
    {
        var result = await _userService.RemoveRoleAsync(id, roleId, cancellationToken);
        if (result.IsSuccess)
            return NoContent();

        if (result.Error is "User not found" or "Role not found" or "User role not found")
            return NotFound(new { error = result.Error });
        if (result.Error is "Cannot remove the only assigned role" or "Cannot remove Admin role from the last active Admin")
            return UnprocessableEntity(new { error = result.Error });

        return BadRequest(new { error = result.Error });
    }
}
