using ERP.Application.Common;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.AI;
using ERP.Application.Services.Interfaces.AI;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.AI;

/// <summary>
/// AI endpoints E195-E201 (spec section 29). The AI is advisory and read-only: it only writes its own job rows.
/// </summary>
// TODO(auth): permissions Ai.FinancialAnalysis.Request, Ai.AnomalyDetection.Request, Ai.CashFlowForecast.Request,
// Ai.ReportSummary.Request and Ai.Read once the permission policies cover them.
[ApiController]
[Route("api/v1/ai")]
public sealed class AiController : ControllerBase
{
    private readonly IAiRequestServices _services;

    public AiController(IAiRequestServices services)
    {
        _services = services;
    }

    /// <summary>E195 - request a financial analysis (202, runs in the background).</summary>
    [HttpPost("financial-analysis")]
    public async Task<ActionResult<AiJobAcceptedDto>> RequestFinancialAnalysis(
        [FromBody] AiFinancialAnalysisRequestDto request, CancellationToken cancellationToken) =>
        Accepted(await _services.RequestFinancialAnalysisAsync(request, cancellationToken));

    /// <summary>E196 - request expense anomaly detection.</summary>
    [HttpPost("anomaly-detection")]
    public async Task<ActionResult<AiJobAcceptedDto>> RequestAnomalyDetection(
        [FromBody] AiAnomalyDetectionRequestDto request, CancellationToken cancellationToken) =>
        Accepted(await _services.RequestAnomalyDetectionAsync(request, cancellationToken));

    /// <summary>E197 - request a cash-flow forecast (an estimate).</summary>
    [HttpPost("cash-flow-forecast")]
    public async Task<ActionResult<AiJobAcceptedDto>> RequestCashFlowForecast(
        [FromBody] AiCashFlowForecastRequestDto request, CancellationToken cancellationToken) =>
        Accepted(await _services.RequestCashFlowForecastAsync(request, cancellationToken));

    /// <summary>E198 - request a summary of a report.</summary>
    [HttpPost("report-summary")]
    public async Task<ActionResult<AiJobAcceptedDto>> RequestReportSummary(
        [FromBody] AiReportSummaryRequestDto request, CancellationToken cancellationToken) =>
        Accepted(await _services.RequestReportSummaryAsync(request, cancellationToken));

    /// <summary>E199 - the caller's AI jobs.</summary>
    [HttpGet("jobs")]
    public async Task<ActionResult<AiJobListDto>> GetJobs(
        [FromQuery] GetAiJobsQueryDto query, CancellationToken cancellationToken)
    {
        var result = await _services.GetJobsAsync(query, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : BadRequest(result);
    }

    /// <summary>E200 - status of one AI job.</summary>
    [HttpGet("jobs/{id:guid}")]
    public async Task<ActionResult<AiJobDto>> GetJob(Guid id, CancellationToken cancellationToken)
    {
        var result = await _services.GetJobAsync(id, cancellationToken);
        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        return result.Error == AiJobErrors.JobNotFound ? NotFound(result) : BadRequest(result);
    }

    /// <summary>E201 - the result of a finished AI job.</summary>
    [HttpGet("jobs/{id:guid}/result")]
    public async Task<ActionResult<AiResultDto>> GetResult(Guid id, CancellationToken cancellationToken)
    {
        var result = await _services.GetResultAsync(id, cancellationToken);
        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        return result.Error switch
        {
            AiJobErrors.JobNotFound => NotFound(result),
            AiJobErrors.JobNotCompleted => Conflict(result),
            AiJobErrors.ResultExpired => UnprocessableEntity(result),
            _ => BadRequest(result)
        };
    }

    private ActionResult<AiJobAcceptedDto> Accepted(GenericResult<AiJobAcceptedDto> result)
    {
        if (result.IsSuccess && result.Data is not null)
        {
            Response.Headers.Location = result.Data.StatusUrl;
            return StatusCode(StatusCodes.Status202Accepted, result.Data);
        }

        return result.Error switch
        {
            AiJobErrors.PeriodRequired
                or AiJobErrors.InvalidPeriod
                or AiJobErrors.PeriodTooLong
                or AiJobErrors.InvalidAnalysisType
                or AiJobErrors.InvalidHorizon
                or AiJobErrors.InvalidReportType
                or AiJobErrors.ReportJobNotSupported => UnprocessableEntity(result),
            _ => BadRequest(result)
        };
    }
}
