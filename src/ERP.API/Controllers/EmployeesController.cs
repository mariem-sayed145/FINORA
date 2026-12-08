using ERP.Application.Abstractions.Identity;
using ERP.Application.DTOs.Organization;
using ERP.Application.Common.Errors;
using ERP.Application.Services.Interfaces.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers;

/// <summary>Manages employee records and their activation state.</summary>
[ApiController]
[Route("api/v1/employees")]
[Authorize]
public class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _employeeService;

    public EmployeesController(IEmployeeService employeeService)
    {
        _employeeService = employeeService;
    }

    /// <summary>Lists employee records using the supported filters, sorting, and pagination.</summary>
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Organization.EmployeesRead)]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetEmployeesQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _employeeService.GetAllAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>Returns one employee by its identifier.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Organization.EmployeesRead)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _employeeService.GetByIdAsync(id, cancellationToken);
        return result.IsFailure ? NotFound(new { error = result.Error }) : Ok(result.Data);
    }

    /// <summary>Creates an employee from the supplied request.</summary>
    [HttpPost]
    [Authorize(Policy = PermissionConstants.Organization.EmployeesCreate)]
    public async Task<IActionResult> Create(
        [FromBody] CreateEmployeeRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _employeeService.CreateAsync(request, cancellationToken);
        if (result.IsFailure)
            return BadRequest(new { error = result.Error });

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    /// <summary>Updates the specified employee.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Organization.EmployeesUpdate)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateEmployeeRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _employeeService.UpdateAsync(id, request, cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : Ok(result.Data);
    }

    /// <summary>Deactivates the specified employee.</summary>
    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = PermissionConstants.Organization.EmployeesActivate)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        var result = await _employeeService.DeactivateAsync(id, cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : Ok();
    }

    /// <summary>Activates the specified employee.</summary>
    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = PermissionConstants.Organization.EmployeesActivate)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        var result = await _employeeService.ActivateAsync(id, cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error }) : Ok();
    }

    /// <summary>Lists open tasks for an employee visible to HR or to their direct manager.</summary>
    [HttpGet("{id:guid}/open-tasks")]
    [Authorize(Policy = PermissionConstants.Organization.EmployeesRead)]
    [Authorize(Policy = PermissionConstants.Operations.TasksRead)]
    public async Task<IActionResult> GetOpenTasks(
        Guid id, [FromQuery] GetEmployeeOpenTasksQueryDto query, CancellationToken cancellationToken)
    {
        if (query.PageNumber < 1 || query.PageSize is < 1 or > GetEmployeeOpenTasksQueryDto.MaximumPageSize)
            return BadRequest(new { error = "INVALID_PAGINATION" });
        if (!new[] { "deadline", "priority" }.Contains(query.SortBy, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { error = "INVALID_SORT" });

        var result = await _employeeService.GetOpenTasksAsync(id, query, cancellationToken);
        if (result.IsSuccess)
            return Ok(result.Data);
        if (result.Error == EmployeeErrors.Forbidden)
            return Forbid();
        if (result.Error == EmployeeErrors.NotFound)
            return NotFound(new { error = result.Error });
        return BadRequest(new { error = result.Error });
    }
}
