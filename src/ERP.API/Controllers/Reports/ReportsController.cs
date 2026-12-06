using ERP.Application.Common.Errors;
using ERP.Application.DTOs.Accounting;
using ERP.Application.DTOs.Reports;
using ERP.Application.Services.Interfaces.Reports;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ERP.Application.Common.Security;

namespace ERP.API.Controllers.Reports;

[ApiController]
[Route("api/v1/reports")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly IReportServices _services;

    public ReportsController(IReportServices services)
    {
        _services = services;
    }

    /// <summary>
    /// E170 - Revenue report.
    /// </summary>
    [HttpGet("revenue")]
    [Authorize(Policy = Permissions.Reports.RevenueRead)]
    public async Task<ActionResult<RevenueReportDto>> GetRevenue(
        [FromQuery] GetRevenueReportQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetRevenueReportAsync(query, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : BadRequest(result);
    }

    /// <summary>
    /// E171 - Expense report.
    /// </summary>
    [HttpGet("expenses")]
    [Authorize(Policy = Permissions.Reports.ExpensesRead)]
    public async Task<ActionResult<ExpenseReportDto>> GetExpenses(
        [FromQuery] GetExpenseReportQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetExpenseReportAsync(query, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : BadRequest(result);
    }

    /// <summary>
    /// E172 - Profit and loss.
    /// </summary>
    [HttpGet("profit-and-loss")]
    [Authorize(Policy = Permissions.Reports.ProfitAndLossRead)]
    public async Task<ActionResult<ProfitAndLossDto>> GetProfitAndLoss(
        [FromQuery] GetProfitAndLossQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetProfitAndLossAsync(query, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : BadRequest(result);
    }

    /// <summary>
    /// E175 - Cash flow.
    /// </summary>
    [HttpGet("cash-flow")]
    [Authorize(Policy = Permissions.Reports.CashFlowRead)]
    public async Task<ActionResult<CashFlowReportDto>> GetCashFlow(
        [FromQuery] GetCashFlowQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetCashFlowAsync(query, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : BadRequest(result);
    }

    /// <summary>
    /// E176 - Trial balance report (same figures as E168).
    /// </summary>
    [HttpGet("trial-balance")]
    [Authorize(Policy = Permissions.Reports.TrialBalanceRead)]
    public async Task<ActionResult<TrialBalanceDto>> GetTrialBalance(
        [FromQuery] GetTrialBalanceQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetTrialBalanceAsync(query, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : BadRequest(result);
    }

    /// <summary>
    /// E177 - Financial KPIs.
    /// </summary>
    [HttpGet("financial-kpis")]
    [Authorize(Policy = Permissions.Reports.FinancialKpisRead)]
    public async Task<ActionResult<FinancialKpisDto>> GetFinancialKpis(
        [FromQuery] GetFinancialKpisQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetFinancialKpisAsync(query, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : BadRequest(result);
    }

    /// <summary>
    /// E173 - Accounts receivable (paged).
    /// </summary>
    [HttpGet("accounts-receivable")]
    [Authorize(Policy = Permissions.Reports.AccountsReceivableRead)]
    public async Task<ActionResult<AccountsReceivableDto>> GetAccountsReceivable(
        [FromQuery] GetAccountsReceivableQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetAccountsReceivableAsync(query, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : BadRequest(result);
    }

    /// <summary>
    /// E178 - Operational KPIs.
    /// TODO(auth): a manager must be limited to their own team (scope rule TBD).
    /// </summary>
    [HttpGet("operational-kpis")]
    [Authorize(Policy = Permissions.Reports.OperationalKpisRead)]
    public async Task<ActionResult<OperationalKpisReportDto>> GetOperationalKpis(
        [FromQuery] GetOperationalKpisQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetOperationalKpisAsync(query, cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        return result.Error == ReportErrors.EmployeeNotFound ? NotFound(result) : BadRequest(result);
    }
}
