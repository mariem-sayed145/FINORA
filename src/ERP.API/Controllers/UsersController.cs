using ERP.Application.Abstractions.Identity;
using ERP.Application.DTOs.Identity;
using ERP.Application.Services.Interfaces.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers;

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

    [HttpGet]
    [Authorize(Policy = PermissionConstants.Identity.UsersRead)]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetUsersQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _userService.GetAllAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Identity.UsersRead)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _userService.GetByIdAsync(id, cancellationToken);
        return result.IsFailure ? NotFound(new { error = result.Error }) : Ok(result.Data);
    }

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

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = PermissionConstants.Identity.UsersDeactivate)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        var result = await _userService.DeactivateAsync(id, cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : Ok();
    }

    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = PermissionConstants.Identity.UsersUpdate)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        var result = await _userService.ActivateAsync(id, cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : Ok();
    }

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

    [HttpGet("{id:guid}/roles")]
    [Authorize(Policy = PermissionConstants.Identity.UsersRead)]
    public async Task<IActionResult> GetRoles(Guid id, CancellationToken cancellationToken)
    {
        var result = await _userService.GetUserRolesAsync(id, cancellationToken);
        return result.IsFailure ? NotFound(new { error = result.Error }) : Ok(result.Data);
    }
}