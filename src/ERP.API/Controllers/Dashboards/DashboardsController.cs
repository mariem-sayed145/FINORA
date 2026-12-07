using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.DTOs.Dashboards;
using ERP.Application.Services.Interfaces.Dashboards;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.Dashboards;

[ApiController]
[Route("api/v1/dashboards")]
[Authorize]
public class DashboardsController : ControllerBase
{
    private readonly IDashboardServices _services;
    private readonly ICurrentUser _currentUser;

    public DashboardsController(
        IDashboardServices services,
        ICurrentUser currentUser)
    {
        _services = services;
        _currentUser = currentUser;
    }

    /// <summary>
    /// E180 - CEO / Management dashboard.
    /// TODO(auth): restrict to the Management role / "Dashboards.Management.Read" permission once authentication is added.
    /// </summary>
    [HttpGet("management")]
    [Authorize(Policy = PermissionConstants.Dashboards.ManagementRead)]
    public async Task<ActionResult<ManagementDashboardDto>> GetManagement(
        [FromQuery] GetManagementDashboardQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetManagementDashboardAsync(query, cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        if (result.Error == DashboardErrors.Forbidden)
            return Forbid();

        // Only period validation can fail here, and it is a client error.
        return BadRequest(result);
    }

    /// <summary>
    /// E181 - Finance dashboard.
    /// TODO(auth): restrict to the Finance role / "Dashboards.Finance.Read" permission once authentication is added.
    /// </summary>
    [HttpGet("finance")]
    [Authorize(Policy = PermissionConstants.Dashboards.FinanceRead)]
    public async Task<ActionResult<FinanceDashboardDto>> GetFinance(
        [FromQuery] GetFinanceDashboardQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetFinanceDashboardAsync(query, cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        if (result.Error == DashboardErrors.Forbidden)
            return Forbid();

        // Only period validation can fail here, and it is a client error.
        return BadRequest(result);
    }

    /// <summary>
    /// E182 - Manager dashboard (the manager's own assignments and team).
    /// </summary>
    [HttpGet("manager")]
    [Authorize(Policy = PermissionConstants.Dashboards.ManagerRead)]
    public async Task<ActionResult<ManagerDashboardDto>> GetManager(
        [FromQuery] GetManagerDashboardQueryDto query,
        CancellationToken cancellationToken)
    {
        var isPrivilegedOversight =
            _currentUser.IsInRole(RoleConstants.Admin) ||
            _currentUser.IsInRole(RoleConstants.Management);

        GetManagerDashboardQueryDto scopedQuery;
        if (isPrivilegedOversight)
        {
            scopedQuery = new GetManagerDashboardQueryDto
            {
                EmployeeId = query.EmployeeId ?? _currentUser.EmployeeId
            };
        }
        else
        {
            if (!_currentUser.EmployeeId.HasValue)
                return Forbid();

            if (query.EmployeeId.HasValue && query.EmployeeId.Value != _currentUser.EmployeeId.Value)
                return Forbid();

            scopedQuery = new GetManagerDashboardQueryDto
            {
                EmployeeId = _currentUser.EmployeeId.Value
            };
        }

        var result = await _services.GetManagerDashboardAsync(scopedQuery, cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        if (result.Error == DashboardErrors.Forbidden)
            return Forbid();

        return result.Error == DashboardErrors.EmployeeNotFound ? NotFound(result) : BadRequest(result);
    }

    /// <summary>
    /// E183 - Employee dashboard (own data only).
    /// </summary>
    [HttpGet("employee")]
    [Authorize(Policy = PermissionConstants.Dashboards.EmployeeRead)]
    public async Task<ActionResult<EmployeeDashboardDto>> GetEmployee(
        [FromQuery] GetEmployeeDashboardQueryDto query,
        CancellationToken cancellationToken)
    {
        var isPrivilegedOversight =
            _currentUser.IsInRole(RoleConstants.Admin) ||
            _currentUser.IsInRole(RoleConstants.Management);

        GetEmployeeDashboardQueryDto scopedQuery;
        if (isPrivilegedOversight)
        {
            scopedQuery = new GetEmployeeDashboardQueryDto
            {
                EmployeeId = query.EmployeeId ?? _currentUser.EmployeeId
            };
        }
        else
        {
            if (!_currentUser.EmployeeId.HasValue)
                return Forbid();

            if (query.EmployeeId.HasValue && query.EmployeeId.Value != _currentUser.EmployeeId.Value)
                return Forbid();

            scopedQuery = new GetEmployeeDashboardQueryDto
            {
                EmployeeId = _currentUser.EmployeeId.Value
            };
        }

        var result = await _services.GetEmployeeDashboardAsync(scopedQuery, cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        if (result.Error == DashboardErrors.Forbidden)
            return Forbid();

        return result.Error == DashboardErrors.EmployeeNotFound ? NotFound(result) : BadRequest(result);
    }
}
