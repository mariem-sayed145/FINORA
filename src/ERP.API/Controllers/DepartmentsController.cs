using ERP.Application.DTOs.Organization;
using ERP.Application.Services.Interfaces.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers;

/// <summary>
/// Manages organizational departments and their hierarchy.
/// </summary>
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

    /// <summary>Lists departments with optional filtering and paging.</summary>
    [HttpGet]
    [Authorize(Policy = "Organization.Departments.Read")]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetDepartmentsQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _departmentService.GetAllAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>Returns the departments as a parent/child tree.</summary>
    [HttpGet("hierarchy")]
    [Authorize(Policy = "Organization.Departments.Read")]
    public async Task<IActionResult> GetHierarchy(CancellationToken cancellationToken)
    {
        var result = await _departmentService.GetHierarchyAsync(cancellationToken);
        return Ok(result);
    }

    /// <summary>Gets a department by id.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = "Organization.Departments.Read")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _departmentService.GetByIdAsync(id, cancellationToken);
        return result.IsFailure ? NotFound(new { error = result.Error }) : Ok(result.Data);
    }

    /// <summary>Creates a department.</summary>
    [HttpPost]
    [Authorize(Policy = "Organization.Departments.Create")]
    public async Task<IActionResult> Create(
        [FromBody] CreateDepartmentRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _departmentService.CreateAsync(request, cancellationToken);
        if (result.IsFailure)
            return BadRequest(new { error = result.Error });

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    /// <summary>Updates a department.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Organization.Departments.Update")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateDepartmentRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _departmentService.UpdateAsync(id, request, cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : Ok(result.Data);
    }
    /// <summary>Deactivates a department.</summary>
    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = "Organization.Departments.Update")]
    public async Task<IActionResult> Deactivate(
    Guid id,
    CancellationToken cancellationToken)
    {
        var result = await _departmentService.DeactivateAsync(id, cancellationToken);

        return result.IsFailure
            ? BadRequest(new { error = result.Error })
            : Ok(new { message = "Department deactivated successfully" });
    }
    /// <summary>Re-activates a department.</summary>
    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = "Organization.Departments.Update")]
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