using System.Text.Json;
using ERP.Application.Abstractions.AI;
using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.AI;
using ERP.Application.DTOs.BackgroundProcessing;
using ERP.Application.Repositories.AI;
using ERP.Application.Services.Interfaces.AI;
using ERP.Application.Services.Interfaces.BackgroundProcessing;
using ERP.Domain.Entities.AI;
using ERP.Domain.Entities.BackgroundProcessing;
using ERP.Domain.Enums;

namespace ERP.Application.Services.Implementations.AI;

/// <summary>Coordinates authorization, audit persistence, and caller-scoped AI job access.</summary>
public class AiRequestServices : IAiRequestServices
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly ICurrentUser _currentUser;
    private readonly IAiRequestRepository _repository;
    private readonly IBackgroundJobServices _backgroundJobs;
    private readonly IGeminiTextGenerator _gemini;

    /// <summary>Creates the AI request service and its authorization/provider dependencies.</summary>
    /// <param name="currentUser">The authenticated caller and current permission view.</param>
    /// <param name="repository">AI audit and job persistence.</param>
    /// <param name="backgroundJobs">Caller-scoped job status/result access.</param>
    /// <param name="gemini">Gemini provider availability and model metadata.</param>
    public AiRequestServices(
        ICurrentUser currentUser,
        IAiRequestRepository repository,
        IBackgroundJobServices backgroundJobs,
        IGeminiTextGenerator gemini)
    {
        _currentUser = currentUser;
        _repository = repository;
        _backgroundJobs = backgroundJobs;
        _gemini = gemini;
    }

    /// <inheritdoc />
    public bool IsConfigured => _gemini.IsConfigured;

    /// <inheritdoc />
    public async Task<GenericResult<JobDto>> SubmitAsync(
        string requestType, object request, string? correlationId, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated || !_currentUser.UserId.HasValue)
            return GenericResult<JobDto>.Failure(AiRequestErrors.NotFound);
        if (!_gemini.IsConfigured)
            return GenericResult<JobDto>.Failure(AiRequestErrors.ProviderUnavailable);

        var permission = PermissionFor(requestType);
        if (permission is null || !_currentUser.HasPermission(permission))
            return GenericResult<JobDto>.Failure("FORBIDDEN");

        var sourcePermission = SourcePermissionForAi(requestType);
        if (sourcePermission is not null && !_currentUser.HasPermission(sourcePermission))
            return GenericResult<JobDto>.Failure("FORBIDDEN");

        if (requestType == "AiReportSummary" && request is ReportSummaryRequestDto summary)
        {
            string? reportType = summary.ReportType;
            if (summary.ReportJobId is { } reportJobId)
            {
                var sourceJob = await _repository.GetReportJobAsync(
                    _currentUser.UserId.Value, reportJobId, cancellationToken);
                if (sourceJob is null || sourceJob.Status != "Completed" || string.IsNullOrWhiteSpace(sourceJob.Payload))
                    return GenericResult<JobDto>.Failure("REPORT_JOB_NOT_FOUND");
                reportType = GetReportType(sourceJob.Payload);
            }

            var reportPermission = reportType is null ? null : ReportPermissionFor(reportType);
            if (reportPermission is null || !_currentUser.HasPermission(reportPermission))
                return GenericResult<JobDto>.Failure("FORBIDDEN");
        }

        var id = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var payload = JsonSerializer.Serialize(new { requestType, request }, JsonOptions);
        var record = new AIRequest
        {
            Id = id,
            RequestedBy = _currentUser.UserId.Value,
            RequestType = requestType,
            Status = AIRequestStatus.Pending,
            InputSummary = requestType,
            Provider = "Google Gemini",
            Model = _gemini.Model,
            CreatedAt = now
        };
        var job = new BackgroundJob
        {
            Id = id,
            RequestedByUserId = _currentUser.UserId.Value,
            JobType = requestType,
            Status = "Pending",
            Payload = payload,
            CorrelationId = correlationId,
            CreatedAt = now
        };

        await _repository.EnqueueAsync(record, job, cancellationToken);
        return GenericResult<JobDto>.Success(Map(job));
    }

    /// <inheritdoc />
    public async Task<PaginatedList<JobDto>> GetAllAsync(
        GetJobsQueryDto query, CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.UserId ?? Guid.Empty;
        var page = await _repository.GetJobsAsync(userId, query, cancellationToken);
        return new PaginatedList<JobDto>(page.Items.Select(Map).ToList(), page.TotalCount, page.PageNumber, page.PageSize);
    }

    /// <inheritdoc />
    public async Task<GenericResult<JobDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.UserId.HasValue)
            return GenericResult<JobDto>.Failure(AiRequestErrors.NotFound);
        var result = await _backgroundJobs.GetByIdAsync(_currentUser.UserId.Value, id, cancellationToken);
        return result.IsSuccess && result.Data is { Type: var type } && IsAiType(type)
            ? GenericResult<JobDto>.Success(result.Data)
            : GenericResult<JobDto>.Failure(AiRequestErrors.NotFound);
    }

    /// <inheritdoc />
    public async Task<GenericResult<AiResultDto>> GetResultAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.UserId.HasValue)
            return GenericResult<AiResultDto>.Failure(AiRequestErrors.NotFound);
        var jobResult = await _backgroundJobs.GetResultAsync(_currentUser.UserId.Value, id, cancellationToken);
        if (!jobResult.IsSuccess || jobResult.Data is null)
        {
            var code = jobResult.Error switch
            {
                BackgroundJobErrors.NotFound => AiRequestErrors.NotFound,
                BackgroundJobErrors.NotCompleted => AiRequestErrors.NotCompleted,
                _ => AiRequestErrors.NoResult
            };
            return GenericResult<AiResultDto>.Failure(code);
        }

        if (!IsAiType(jobResult.Data.Type) || string.IsNullOrWhiteSpace(jobResult.Data.Result))
            return GenericResult<AiResultDto>.Failure(AiRequestErrors.NotFound);

        try
        {
            using var document = JsonDocument.Parse(jobResult.Data.Result);
            return GenericResult<AiResultDto>.Success(new AiResultDto
            {
                JobId = id,
                Type = jobResult.Data.Type,
                Result = document.RootElement.Clone(),
                CompletedAt = jobResult.Data.CompletedAt
            });
        }
        catch (JsonException)
        {
            return GenericResult<AiResultDto>.Failure(AiRequestErrors.NoResult);
        }
    }

    private static string? PermissionFor(string requestType) => requestType switch
    {
        "AiFinancialAnalysis" => PermissionConstants.Ai.FinancialAnalysisRequest,
        "AiAnomalyDetection" => PermissionConstants.Ai.AnomalyDetectionRequest,
        "AiCashFlowForecast" => PermissionConstants.Ai.CashFlowForecastRequest,
        "AiReportSummary" => PermissionConstants.Ai.ReportSummaryRequest,
        _ => null
    };

    private static bool IsAiType(string type) => PermissionFor(type) is not null;

    private static string? ReportPermissionFor(string reportType) => reportType switch
    {
        "Revenue" => PermissionConstants.Reports.RevenueRead,
        "Expenses" => PermissionConstants.Reports.ExpensesRead,
        "ProfitAndLoss" => PermissionConstants.Reports.ProfitAndLossRead,
        "AccountsReceivable" => PermissionConstants.Reports.AccountsReceivableRead,
        "CashFlow" => PermissionConstants.Reports.CashFlowRead,
        "TrialBalance" => PermissionConstants.Reports.TrialBalanceRead,
        _ => null
    };

    private static string? SourcePermissionForAi(string requestType) => requestType switch
    {
        "AiFinancialAnalysis" => PermissionConstants.Reports.ProfitAndLossRead,
        "AiAnomalyDetection" => PermissionConstants.Reports.ExpensesRead,
        "AiCashFlowForecast" => PermissionConstants.Reports.CashFlowRead,
        _ => null
    };

    private static string? GetReportType(string payload)
    {
        try
        {
            using var document = JsonDocument.Parse(payload);
            return document.RootElement.TryGetProperty("meta", out var meta) &&
                   meta.TryGetProperty("report", out var report)
                ? report.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static JobDto Map(BackgroundJob job) => new()
    {
        Id = job.Id,
        Type = job.JobType,
        Status = job.Status switch
        {
            "Pending" => "Queued",
            "Processing" => "Running",
            "Completed" => "Succeeded",
            _ => job.Status
        },
        RequestedBy = job.RequestedByUserId,
        ParametersSummary = job.JobType,
        CreatedAt = job.CreatedAt,
        StartedAt = job.StartedAt,
        CompletedAt = job.CompletedAt,
        ResultAvailable = job.Status == "Completed" && !string.IsNullOrWhiteSpace(job.Payload),
        ErrorSummary = job.ErrorMessage,
        CorrelationId = job.CorrelationId
    };
}
