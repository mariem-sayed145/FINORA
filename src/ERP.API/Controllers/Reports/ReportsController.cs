using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.DTOs.Accounting;
using ERP.Application.DTOs.Reports;
using ERP.Application.Services.Interfaces.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.Reports;

[ApiController]
[Route("api/v1/reports")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly IReportServices _services;
    private readonly ICurrentUser _currentUser;

    public ReportsController(
        IReportServices services,
        ICurrentUser currentUser)
    {
        _services = services;
        _currentUser = currentUser;
    }

    /// <summary>
    /// E170 - Revenue report.
    /// TODO(auth): require "Reports.Revenue.Read" (Management, Finance) once authentication is added.
    /// </summary>
    [HttpGet("revenue")]
    [Authorize(Policy = PermissionConstants.Reports.RevenueRead)]
    public async Task<ActionResult<RevenueReportDto>> GetRevenue(
        [FromQuery] GetRevenueReportQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetRevenueReportAsync(query, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : BadRequest(result);
    }

    /// <summary>
    /// E171 - Expense report.
    /// TODO(auth): require "Reports.Expenses.Read" (Management, Finance) once authentication is added.
    /// </summary>
    [HttpGet("expenses")]
    [Authorize(Policy = PermissionConstants.Reports.ExpensesRead)]
    public async Task<ActionResult<ExpenseReportDto>> GetExpenses(
        [FromQuery] GetExpenseReportQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetExpenseReportAsync(query, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : BadRequest(result);
    }

    /// <summary>
    /// E172 - Profit and loss.
    /// TODO(auth): require "Reports.ProfitAndLoss.Read" (Management, Finance) once authentication is added.
    /// </summary>
    [HttpGet("profit-and-loss")]
    [Authorize(Policy = PermissionConstants.Reports.ProfitAndLossRead)]
    public async Task<ActionResult<ProfitAndLossDto>> GetProfitAndLoss(
        [FromQuery] GetProfitAndLossQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetProfitAndLossAsync(query, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : BadRequest(result);
    }

    /// <summary>
    /// E175 - Cash flow.
    /// TODO(auth): require "Reports.CashFlow.Read" (Management, Finance) once authentication is added.
    /// </summary>
    [HttpGet("cash-flow")]
    [Authorize(Policy = PermissionConstants.Reports.CashFlowRead)]
    public async Task<ActionResult<CashFlowReportDto>> GetCashFlow(
        [FromQuery] GetCashFlowQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetCashFlowAsync(query, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : BadRequest(result);
    }

    /// <summary>
    /// E176 - Trial balance report (same figures as E168).
    /// TODO(auth): require "Reports.TrialBalance.Read" (Finance) once authentication is added.
    /// </summary>
    [HttpGet("trial-balance")]
    [Authorize(Policy = PermissionConstants.Reports.TrialBalanceRead)]
    public async Task<ActionResult<TrialBalanceDto>> GetTrialBalance(
        [FromQuery] GetTrialBalanceQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetTrialBalanceAsync(query, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : BadRequest(result);
    }

    /// <summary>
    /// E177 - Financial KPIs.
    /// TODO(auth): require "Reports.FinancialKpis.Read" (Management) once authentication is added.
    /// </summary>
    [HttpGet("financial-kpis")]
    [Authorize(Policy = PermissionConstants.Reports.FinancialKpisRead)]
    public async Task<ActionResult<FinancialKpisDto>> GetFinancialKpis(
        [FromQuery] GetFinancialKpisQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetFinancialKpisAsync(query, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : BadRequest(result);
    }

    /// <summary>
    /// E173 - Accounts receivable (paged).
    /// TODO(auth): require "Reports.AccountsReceivable.Read" (Finance, Management) once authentication is added.
    /// </summary>
    [HttpGet("accounts-receivable")]
    [Authorize(Policy = PermissionConstants.Reports.AccountsReceivableRead)]
    public async Task<ActionResult<AccountsReceivableDto>> GetAccountsReceivable(
        [FromQuery] GetAccountsReceivableQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetAccountsReceivableAsync(query, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : BadRequest(result);
    }

    /// <summary>
    /// E178 - Operational KPIs.
    /// TODO(auth): require "Reports.OperationalKpis.Read"; a manager must be limited to their own team (scope rule TBD).
    /// </summary>
    [HttpGet("operational-kpis")]
    [Authorize(Policy = PermissionConstants.Reports.OperationalKpisRead)]
    public async Task<ActionResult<OperationalKpisReportDto>> GetOperationalKpis(
        [FromQuery] GetOperationalKpisQueryDto query,
        CancellationToken cancellationToken)
    {
        var isPrivilegedOversight =
            _currentUser.IsInRole(RoleConstants.Admin) ||
            _currentUser.IsInRole(RoleConstants.Management);

        GetOperationalKpisQueryDto scopedQuery = query;
        if (!isPrivilegedOversight)
        {
            if (!_currentUser.EmployeeId.HasValue)
                return Forbid();

            if (query.ManagerId.HasValue && query.ManagerId.Value != _currentUser.EmployeeId.Value)
                return Forbid();

            scopedQuery = new GetOperationalKpisQueryDto
            {
                From = query.From,
                To = query.To,
                ManagerId = _currentUser.EmployeeId.Value,
                EmployeeId = query.EmployeeId
            };
        }

        var result = await _services.GetOperationalKpisAsync(scopedQuery, cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        if (result.Error == ReportErrors.Forbidden)
            return Forbid();

        return result.Error == ReportErrors.EmployeeNotFound ? NotFound(result) : BadRequest(result);
    }
}
