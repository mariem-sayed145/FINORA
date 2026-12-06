using ERP.Application.DTOs.Identity;
using ERP.Application.Services.Interfaces.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers;

/// <summary>
/// Manages system user accounts and their role assignments.
/// </summary>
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

    /// <summary>Lists users with optional filtering and paging.</summary>
    [HttpGet]
    [Authorize(Policy = "Identity.Users.Read")]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetUsersQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _userService.GetAllAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>Gets a single user by id.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = "Identity.Users.Read")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _userService.GetByIdAsync(id, cancellationToken);
        return result.IsFailure ? NotFound(new { error = result.Error }) : Ok(result.Data);
    }

    /// <summary>Creates a user account.</summary>
    [HttpPost]
    [Authorize(Policy = "Identity.Users.Create")]
    public async Task<IActionResult> Create(
        [FromBody] CreateUserRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _userService.CreateAsync(request, cancellationToken);
        if (result.IsFailure)
            return BadRequest(new { error = result.Error });

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    /// <summary>Updates a user's profile data.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Identity.Users.Update")]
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

    /// <summary>Deactivates a user so they can no longer sign in.</summary>
    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = "Identity.Users.Deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        var result = await _userService.DeactivateAsync(id, cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : Ok();
    }

    /// <summary>Re-activates a previously deactivated user.</summary>
    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = "Identity.Users.Update")]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        var result = await _userService.ActivateAsync(id, cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : Ok();
    }

    /// <summary>Replaces the roles assigned to a user.</summary>
    [HttpPut("{id:guid}/roles")]
    [Authorize(Policy = "Identity.Users.Update")]
    public async Task<IActionResult> AssignRoles(
        Guid id,
        [FromBody] AssignRolesRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _userService.AssignRolesAsync(id, request, cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : Ok(result.Data);
    }

    /// <summary>Lists the roles assigned to a user.</summary>
    [HttpGet("{id:guid}/roles")]
    [Authorize(Policy = "Identity.Users.Read")]
    public async Task<IActionResult> GetRoles(Guid id, CancellationToken cancellationToken)
    {
        var result = await _userService.GetUserRolesAsync(id, cancellationToken);
        return result.IsFailure ? NotFound(new { error = result.Error }) : Ok(result.Data);
    }
}