using ERP.Application.Common.Errors;
using ERP.Application.DTOs.Dashboards;
using ERP.Application.Services.Interfaces.Dashboards;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ERP.Application.Common.Security;

namespace ERP.API.Controllers.Dashboards;

[ApiController]
[Route("api/v1/dashboards")]
[Authorize]
public class DashboardsController : ControllerBase
{
    private readonly IDashboardServices _services;

    public DashboardsController(IDashboardServices services)
    {
        _services = services;
    }

    /// <summary>
    /// E180 - CEO / Management dashboard.
    /// </summary>
    [HttpGet("management")]
    [Authorize(Policy = Permissions.Dashboards.ManagementRead)]
    public async Task<ActionResult<ManagementDashboardDto>> GetManagement(
        [FromQuery] GetManagementDashboardQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetManagementDashboardAsync(query, cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        // Only period validation can fail here, and it is a client error.
        return BadRequest(result);
    }

    /// <summary>
    /// E181 - Finance dashboard.
    /// </summary>
    [HttpGet("finance")]
    [Authorize(Policy = Permissions.Dashboards.FinanceRead)]
    public async Task<ActionResult<FinanceDashboardDto>> GetFinance(
        [FromQuery] GetFinanceDashboardQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetFinanceDashboardAsync(query, cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        // Only period validation can fail here, and it is a client error.
        return BadRequest(result);
    }

    /// <summary>
    /// E182 - Manager dashboard (the manager's own assignments and team).
    /// TODO(auth): take the manager from the signed-in user, and drop employeeId.
    /// </summary>
    [HttpGet("manager")]
    [Authorize(Policy = Permissions.Dashboards.ManagerRead)]
    public async Task<ActionResult<ManagerDashboardDto>> GetManager(
        [FromQuery] GetManagerDashboardQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetManagerDashboardAsync(query, cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        return result.Error == DashboardErrors.EmployeeNotFound ? NotFound(result) : BadRequest(result);
    }

    /// <summary>
    /// E183 - Employee dashboard (own data only).
    /// TODO(auth): take the employee from the signed-in user, and drop employeeId.
    /// </summary>
    [HttpGet("employee")]
    [Authorize(Policy = Permissions.Dashboards.EmployeeRead)]
    public async Task<ActionResult<EmployeeDashboardDto>> GetEmployee(
        [FromQuery] GetEmployeeDashboardQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetEmployeeDashboardAsync(query, cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        return result.Error == DashboardErrors.EmployeeNotFound ? NotFound(result) : BadRequest(result);
    }
}
