using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.DTOs.Accounting;
using ERP.Application.DTOs.Reports;
using ERP.Application.Services.Interfaces.BackgroundProcessing;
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
    private readonly IBackgroundJobServices _backgroundJobs;

    public ReportsController(
        IReportServices services,
        ICurrentUser currentUser,
        IBackgroundJobServices backgroundJobs)
    {
        _services = services;
        _currentUser = currentUser;
        _backgroundJobs = backgroundJobs;
    }

    /// <summary>
    /// E170 - Revenue report.
    /// Requires the report permission; managers cannot access financial reports unless granted that permission.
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
    /// Requires the report permission; managers cannot access financial reports unless granted that permission.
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
    /// Requires the report permission; managers cannot access financial reports unless granted that permission.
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
    /// Requires the report permission; managers cannot access financial reports unless granted that permission.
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
    /// Requires the report permission through the authorization policy.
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
    /// Requires the report permission through the authorization policy.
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
    /// Requires the report permission through the authorization policy.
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
    /// Managers are restricted to their own manager scope by the service.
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

    /// <summary>E100 - returns employee task performance and approved timesheet hours for a period.</summary>
    [HttpGet("/api/v1/performance/employees/{employeeId:guid}")]
    [Authorize(Policy = PermissionConstants.Performance.Read)]
    public async Task<ActionResult<EmployeePerformanceDto>> GetEmployeePerformance(
        Guid employeeId, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetEmployeePerformanceAsync(employeeId, from, to, cancellationToken);
        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);
        if (result.Error == ReportErrors.Forbidden)
            return Forbid();
        return result.Error == ReportErrors.EmployeeNotFound ? NotFound(result) : BadRequest(result);
    }

    /// <summary>E179 - queues generation of a supported financial report.</summary>
    [HttpPost("generate")]
    [Authorize(Policy = PermissionConstants.Reports.Generate)]
    public async Task<IActionResult> Generate(
        [FromBody] GenerateReportRequestDto request,
        CancellationToken cancellationToken)
    {
        if (request.Parameters.ValueKind != System.Text.Json.JsonValueKind.Object)
            return BadRequest(new { error = "REPORT_PARAMETERS_INVALID" });

        var reportPermission = request.ReportType switch
        {
            "Revenue" => PermissionConstants.Reports.RevenueRead,
            "Expenses" => PermissionConstants.Reports.ExpensesRead,
            "ProfitAndLoss" => PermissionConstants.Reports.ProfitAndLossRead,
            "AccountsReceivable" => PermissionConstants.Reports.AccountsReceivableRead,
            "CashFlow" => PermissionConstants.Reports.CashFlowRead,
            "TrialBalance" => PermissionConstants.Reports.TrialBalanceRead,
            _ => null
        };

        if (reportPermission is null)
            return UnprocessableEntity(new { error = "REPORT_TYPE_UNSUPPORTED" });
        if (!_currentUser.HasPermission(reportPermission))
            return Forbid();
        if (!_currentUser.UserId.HasValue)
            return Unauthorized();

        var payload = System.Text.Json.JsonSerializer.Serialize(request);
        var result = await _backgroundJobs.EnqueueAsync(
            _currentUser.UserId.Value,
            "ReportGeneration",
            payload,
            Request.Headers["X-Correlation-Id"].ToString(),
            cancellationToken);

        if (!result.IsSuccess || result.Data is null)
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { error = "REPORT_JOB_UNAVAILABLE" });

        var statusUrl = $"/api/v1/jobs/{result.Data.Id}";
        return Accepted(statusUrl, new
        {
            jobId = result.Data.Id,
            type = result.Data.Type,
            status = result.Data.Status,
            statusUrl
        });
    }
}
