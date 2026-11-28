using ERP.Application.Common.Results;
using ERP.Application.DTOs.AI;

namespace ERP.Application.Services.Interfaces.AI;

public interface IAiRequestServices
{
    /// <summary>E195</summary>
    Task<GenericResult<AiJobAcceptedDto>> RequestFinancialAnalysisAsync(AiFinancialAnalysisRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>E196</summary>
    Task<GenericResult<AiJobAcceptedDto>> RequestAnomalyDetectionAsync(AiAnomalyDetectionRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>E197</summary>
    Task<GenericResult<AiJobAcceptedDto>> RequestCashFlowForecastAsync(AiCashFlowForecastRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>E198</summary>
    Task<GenericResult<AiJobAcceptedDto>> RequestReportSummaryAsync(AiReportSummaryRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>E199</summary>
    Task<GenericResult<AiJobListDto>> GetJobsAsync(GetAiJobsQueryDto query, CancellationToken cancellationToken = default);

    /// <summary>E200</summary>
    Task<GenericResult<AiJobDto>> GetJobAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>E201</summary>
    Task<GenericResult<AiResultDto>> GetResultAsync(Guid id, CancellationToken cancellationToken = default);
}
