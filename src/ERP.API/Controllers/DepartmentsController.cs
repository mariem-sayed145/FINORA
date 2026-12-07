using ERP.Application.Abstractions.Identity;
using ERP.Application.DTOs.Organization;
using ERP.Application.Services.Interfaces.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers;

[ApiController]
[Route("api/v1/departments")]
[Authorize]
public class DepartmentsController : ControllerBase
{
    private readonly IDepartmentService _departmentService;

    public DepartmentsController(IDepartmentService departmentService)
    {
        _departmentService = departmentService;
    }

    [HttpGet]
    [Authorize(Policy = PermissionConstants.Organization.DepartmentsRead)]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetDepartmentsQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _departmentService.GetAllAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("hierarchy")]
    [Authorize(Policy = PermissionConstants.Organization.DepartmentsRead)]
    public async Task<IActionResult> GetHierarchy(CancellationToken cancellationToken)
    {
        var result = await _departmentService.GetHierarchyAsync(cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Organization.DepartmentsRead)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _departmentService.GetByIdAsync(id, cancellationToken);
        return result.IsFailure ? NotFound(new { error = result.Error }) : Ok(result.Data);
    }

    [HttpPost]
    [Authorize(Policy = PermissionConstants.Organization.DepartmentsCreate)]
    public async Task<IActionResult> Create(
        [FromBody] CreateDepartmentRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _departmentService.CreateAsync(request, cancellationToken);
        if (result.IsFailure)
            return BadRequest(new { error = result.Error });

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Organization.DepartmentsUpdate)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateDepartmentRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _departmentService.UpdateAsync(id, request, cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : Ok(result.Data);
    }
    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = PermissionConstants.Organization.DepartmentsActivate)]
    public async Task<IActionResult> Deactivate(
    Guid id,
    CancellationToken cancellationToken)
    {
        var result = await _departmentService.DeactivateAsync(id, cancellationToken);

        return result.IsFailure
            ? BadRequest(new { error = result.Error })
            : Ok(new { message = "Department deactivated successfully" });
    }
    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = PermissionConstants.Organization.DepartmentsActivate)]
    public async Task<IActionResult> Activate(
    Guid id,
    CancellationToken cancellationToken)
    {
        var result = await _departmentService.ActivateAsync(id, cancellationToken);

        return result.IsFailure
            ? BadRequest(new { error = result.Error })
            : Ok(new { message = "Department activated successfully" });
    }
}