using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.DTOs.AI;
using ERP.Application.DTOs.BackgroundProcessing;
using ERP.Application.Services.Interfaces.AI;
using ERP.Application.Services.Implementations.BackgroundProcessing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.AI;

/// <summary>Submits Gemini-powered advisory analysis and retrieves the caller's AI jobs/results.</summary>
[ApiController]
[Route("api/v1/ai")]
[Authorize]
public sealed class AiController(IAiRequestServices services) : ControllerBase
{
    private static readonly string[] AiTypes =
        ["AiFinancialAnalysis", "AiAnomalyDetection", "AiCashFlowForecast", "AiReportSummary"];

    /// <summary>Queues an advisory analysis of trusted profit-and-loss figures.</summary>
    /// <param name="request">Analysis question and inclusive reporting period.</param>
    /// <param name="ct">Request cancellation token.</param>
    /// <returns>An accepted AI job, or an authorization, validation, or provider-availability error.</returns>
    [HttpPost("financial-analysis")]
    [Authorize(Policy = PermissionConstants.Ai.FinancialAnalysisRequest)]
    public Task<IActionResult> FinancialAnalysis(
        [FromBody] FinancialAnalysisRequestDto request, CancellationToken ct) =>
        Submit("AiFinancialAnalysis", request, ct);

    /// <summary>Queues advisory anomaly detection over approved and paid expenses.</summary>
    /// <param name="request">Date range and optional expense category or contract filters.</param>
    /// <param name="ct">Request cancellation token.</param>
    /// <returns>An accepted AI job, or an authorization, validation, or provider-availability error.</returns>
    [HttpPost("anomaly-detection")]
    [Authorize(Policy = PermissionConstants.Ai.AnomalyDetectionRequest)]
    public Task<IActionResult> AnomalyDetection(
        [FromBody] AnomalyDetectionRequestDto request, CancellationToken ct) =>
        request.From > request.To
            ? Task.FromResult<IActionResult>(BadRequest(new { error = "AI_INVALID_PERIOD" }))
            : Submit("AiAnomalyDetection", request, ct);

    /// <summary>Queues a cash-flow estimate based on historical cash movements.</summary>
    /// <param name="request">Forecast horizon in days.</param>
    /// <param name="ct">Request cancellation token.</param>
    /// <returns>An accepted AI job, or an authorization, validation, or provider-availability error.</returns>
    [HttpPost("cash-flow-forecast")]
    [Authorize(Policy = PermissionConstants.Ai.CashFlowForecastRequest)]
    public Task<IActionResult> CashFlowForecast(
        [FromBody] CashFlowForecastRequestDto request, CancellationToken ct) =>
        Submit("AiCashFlowForecast", request, ct);

    /// <summary>Queues an advisory summary of a report the caller is allowed to read.</summary>
    /// <param name="request">Either an owned report job id or a report type and parameters.</param>
    /// <param name="ct">Request cancellation token.</param>
    /// <returns>An accepted AI job, or an authorization, validation, or provider-availability error.</returns>
    [HttpPost("report-summary")]
    [Authorize(Policy = PermissionConstants.Ai.ReportSummaryRequest)]
    public Task<IActionResult> ReportSummary(
        [FromBody] ReportSummaryRequestDto request, CancellationToken ct) =>
        Submit("AiReportSummary", request, ct);

    /// <summary>Lists the authenticated caller's AI jobs.</summary>
    /// <param name="query">Filters, sorting, and paging options.</param>
    /// <param name="ct">Request cancellation token.</param>
    /// <returns>A page containing only the caller's AI jobs.</returns>
    [HttpGet("jobs")]
    [Authorize(Policy = PermissionConstants.Ai.Read)]
    public async Task<IActionResult> GetJobs([FromQuery] GetJobsQueryDto query, CancellationToken ct)
    {
        if (query.PageNumber < 1 || query.PageSize is < 1 or > GetJobsQueryDto.MaximumPageSize)
            return BadRequest(new { error = "INVALID_PAGINATION" });
        if (!string.IsNullOrWhiteSpace(query.Type) && !AiTypes.Contains(query.Type, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { error = "INVALID_AI_JOB_TYPE" });
        if (!string.IsNullOrWhiteSpace(query.Status) && !BackgroundJobServices.ApiStatuses.Contains(
                query.Status, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { error = "INVALID_JOB_STATUS" });
        if (!new[] { "createdAt", "status" }.Contains(query.SortBy, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { error = "INVALID_SORT" });

        return Ok(await services.GetAllAsync(query, ct));
    }

    /// <summary>Gets the status of one AI job owned by the authenticated caller.</summary>
    /// <param name="id">AI job identifier.</param>
    /// <param name="ct">Request cancellation token.</param>
    /// <returns>The job status, or 404 when the job is missing or belongs to another user.</returns>
    [HttpGet("jobs/{id:guid}")]
    [Authorize(Policy = PermissionConstants.Ai.Read)]
    public async Task<IActionResult> GetJob(Guid id, CancellationToken ct)
    {
        var result = await services.GetByIdAsync(id, ct);
        return result.IsSuccess ? Ok(result.Data) : NotFound(new { error = result.Error });
    }

    /// <summary>Gets the completed result of one AI job owned by the authenticated caller.</summary>
    /// <param name="id">AI job identifier.</param>
    /// <param name="ct">Request cancellation token.</param>
    /// <returns>The result, or a status error when it is missing or not yet available.</returns>
    [HttpGet("jobs/{id:guid}/result")]
    [Authorize(Policy = PermissionConstants.Ai.Read)]
    public async Task<IActionResult> GetResult(Guid id, CancellationToken ct)
    {
        var result = await services.GetResultAsync(id, ct);
        if (result.IsSuccess)
            return Ok(result.Data);

        return result.Error switch
        {
            AiRequestErrors.NotFound => NotFound(new { error = result.Error }),
            AiRequestErrors.NotCompleted or AiRequestErrors.NoResult => Conflict(new { error = result.Error }),
            _ => BadRequest(new { error = result.Error })
        };
    }

    private async Task<IActionResult> Submit(string type, object request, CancellationToken ct)
    {
        if (!services.IsConfigured)
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { error = AiRequestErrors.ProviderUnavailable });

        var result = await services.SubmitAsync(type, request, Request.Headers["X-Correlation-Id"].ToString(), ct);
        if (!result.IsSuccess || result.Data is null)
        {
            return result.Error switch
            {
                AiRequestErrors.ProviderUnavailable => StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { error = result.Error }),
                "REPORT_JOB_NOT_FOUND" => NotFound(new { error = result.Error }),
                "FORBIDDEN" => Forbid(),
                _ => BadRequest(new { error = result.Error })
            };
        }

        var statusUrl = $"/api/v1/ai/jobs/{result.Data.Id}";
        Response.Headers.Location = statusUrl;
        return Accepted(statusUrl, new
        {
            jobId = result.Data.Id,
            type = result.Data.Type,
            status = result.Data.Status,
            statusUrl
        });
    }
}
