using System.Text.Json;
using ERP.Application.Abstractions.Identity;
using ERP.Application.Common;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.AI;
using ERP.Application.Repositories.AI;
using ERP.Application.Repositories.Audit;
using ERP.Application.Services.Interfaces.AI;
using ERP.Domain.Entities.AI;
using ERP.Domain.Entities.Audit;
using ERP.Domain.Enums;

namespace ERP.Application.Services.Implementations.AI;

/// <summary>
/// E195-E201. A request is checked, saved as a queued job and audited in the same save, and answered with 202.
/// The job is run later by the worker. Jobs are visible only to the user who asked.
/// </summary>
public class AiRequestServices : IAiRequestServices
{
    public const int MaximumPeriodDays = 731;

    private static readonly string[] AnalysisTypes = ["TrendsAndRisks", "Profitability", "CashPosition"];
    private static readonly string[] ReportTypes = ["ProfitAndLoss", "Expenses", "CashFlow", "FinancialKpis"];
    private static readonly int[] Horizons = [30, 60, 90];

    private readonly IAiRequestRepository _requests;
    private readonly IAuditLogRepository _audit;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _clock;

    public AiRequestServices(
        IAiRequestRepository requests,
        IAuditLogRepository audit,
        ICurrentUser currentUser,
        TimeProvider clock)
    {
        _requests = requests;
        _audit = audit;
        _currentUser = currentUser;
        _clock = clock;
    }

    // TODO(auth): the permissions Ai.*.Request / Ai.Read are not enforced yet. Without a signed-in user the
    // requests belong to Guid.Empty so the endpoints can still be tried in Swagger.
    private Guid Owner => _currentUser.UserId ?? Guid.Empty;

    public Task<GenericResult<AiJobAcceptedDto>> RequestFinancialAnalysisAsync(
        AiFinancialAnalysisRequestDto request, CancellationToken cancellationToken = default)
    {
        var analysisType = string.IsNullOrWhiteSpace(request.AnalysisType) ? "TrendsAndRisks" : request.AnalysisType.Trim();
        if (!AnalysisTypes.Contains(analysisType, StringComparer.OrdinalIgnoreCase))
            return Fail(AiJobErrors.InvalidAnalysisType);

        var periodError = CheckPeriod(request.Period?.From, request.Period?.To);
        if (periodError is not null)
            return Fail(periodError);

        var question = AiPromptBuilder.Sanitize(request.Question, AiPromptBuilder.MaximumQuestionLength);

        return CreateAsync(AiJobTypes.FinancialAnalysis, new AiJobParameters(
            From: request.Period!.From,
            To: request.Period.To,
            AnalysisType: AnalysisTypes.First(t => t.Equals(analysisType, StringComparison.OrdinalIgnoreCase)),
            Question: question.Length == 0 ? null : question), question.Length > 0, cancellationToken);
    }

    public Task<GenericResult<AiJobAcceptedDto>> RequestAnomalyDetectionAsync(
        AiAnomalyDetectionRequestDto request, CancellationToken cancellationToken = default)
    {
        var periodError = CheckPeriod(request.From, request.To);
        if (periodError is not null)
            return Fail(periodError);

        return CreateAsync(AiJobTypes.AnomalyDetection, new AiJobParameters(
            From: request.From,
            To: request.To,
            CategoryId: request.CategoryId,
            ContractId: request.ContractId), false, cancellationToken);
    }

    public Task<GenericResult<AiJobAcceptedDto>> RequestCashFlowForecastAsync(
        AiCashFlowForecastRequestDto request, CancellationToken cancellationToken = default)
    {
        var horizon = request.HorizonDays ?? 60;
        if (!Horizons.Contains(horizon))
            return Fail(AiJobErrors.InvalidHorizon);

        return CreateAsync(AiJobTypes.CashFlowForecast, new AiJobParameters(HorizonDays: horizon), false, cancellationToken);
    }

    public Task<GenericResult<AiJobAcceptedDto>> RequestReportSummaryAsync(
        AiReportSummaryRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request.ReportJobId is not null)
            return Fail(AiJobErrors.ReportJobNotSupported);

        var reportType = ReportTypes.FirstOrDefault(t => t.Equals(request.ReportType?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (reportType is null)
            return Fail(AiJobErrors.InvalidReportType);

        var periodError = CheckPeriod(request.Parameters?.From, request.Parameters?.To);
        if (periodError is not null)
            return Fail(periodError);

        return CreateAsync(AiJobTypes.ReportSummary, new AiJobParameters(
            From: request.Parameters!.From,
            To: request.Parameters.To,
            ReportType: reportType), false, cancellationToken);
    }

    public async Task<GenericResult<AiJobListDto>> GetJobsAsync(
        GetAiJobsQueryDto query, CancellationToken cancellationToken = default)
    {
        if (query.PageNumber < 1 || query.PageSize < 1 || query.PageSize > 100)
            return GenericResult<AiJobListDto>.Failure(AiJobErrors.InvalidPaging);

        string? type = null;
        if (!string.IsNullOrWhiteSpace(query.Type))
        {
            type = AiJobTypes.All.FirstOrDefault(t => t.Equals(query.Type.Trim(), StringComparison.OrdinalIgnoreCase));
            if (type is null)
                return GenericResult<AiJobListDto>.Failure(AiJobErrors.InvalidType);
        }

        AIRequestStatus? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!AiJobStatusMapper.TryParse(query.Status, out var parsed))
                return GenericResult<AiJobListDto>.Failure(AiJobErrors.InvalidStatus);

            status = parsed;
        }

        var (items, total) = await _requests.ListAsync(
            Owner, type, status, query.CreatedFrom, query.CreatedTo, query.PageNumber, query.PageSize, cancellationToken);

        return GenericResult<AiJobListDto>.Success(new AiJobListDto
        {
            Items = items.Select(ToDto).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total,
            TotalPages = (int)Math.Ceiling(total / (double)query.PageSize)
        });
    }

    public async Task<GenericResult<AiJobDto>> GetJobAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var request = await FindOwnedAsync(id, cancellationToken);
        return request is null
            ? GenericResult<AiJobDto>.Failure(AiJobErrors.JobNotFound)
            : GenericResult<AiJobDto>.Success(ToDto(request));
    }

    public async Task<GenericResult<AiResultDto>> GetResultAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var request = await FindOwnedAsync(id, cancellationToken);
        if (request is null)
            return GenericResult<AiResultDto>.Failure(AiJobErrors.JobNotFound);

        if (request.Status != AIRequestStatus.Completed)
            return GenericResult<AiResultDto>.Failure(AiJobErrors.JobNotCompleted);

        var stored = await _requests.GetResultAsync(id, cancellationToken);
        if (stored is null)
            return GenericResult<AiResultDto>.Failure(AiJobErrors.ResultExpired);

        if (stored.ExpiresAt is { } expiresAt && expiresAt <= _clock.GetUtcNow().UtcDateTime)
            return GenericResult<AiResultDto>.Failure(AiJobErrors.ResultExpired);

        var dto = JsonSerializer.Deserialize<AiResultDto>(stored.ResultJson, AiJobParameters.Json);
        return dto is null
            ? GenericResult<AiResultDto>.Failure(AiJobErrors.InternalError)
            : GenericResult<AiResultDto>.Success(dto);
    }

    private async Task<GenericResult<AiJobAcceptedDto>> CreateAsync(
        string type, AiJobParameters parameters, bool hasQuestion, CancellationToken cancellationToken)
    {
        var now = _clock.GetUtcNow().UtcDateTime;

        var request = new AIRequest
        {
            RequestedBy = Owner,
            RequestType = type,
            Status = AIRequestStatus.Pending,
            InputSummary = parameters.ToJson(),
            CreatedAt = now
        };

        await _requests.AddAsync(request, cancellationToken);

        // The audit row records who asked what and for which scope. It never holds the question text.
        await _audit.AddAsync(new AuditLog
        {
            ActorId = _currentUser.UserId,
            Action = "AiRequestSubmitted",
            EntityType = nameof(AIRequest),
            EntityId = request.Id.ToString(),
            NewValues = JsonSerializer.Serialize(new
            {
                type,
                from = parameters.From,
                to = parameters.To,
                parameters.ReportType,
                parameters.HorizonDays,
                hasQuestion
            }),
            OccurredAt = now
        }, cancellationToken);

        await _requests.SaveChangesAsync(cancellationToken);

        return GenericResult<AiJobAcceptedDto>.Success(new AiJobAcceptedDto
        {
            JobId = request.Id,
            Type = type,
            Status = "Queued",
            StatusUrl = $"/api/v1/ai/jobs/{request.Id}"
        });
    }

    private async Task<AIRequest?> FindOwnedAsync(Guid id, CancellationToken cancellationToken)
    {
        var request = await _requests.GetAsync(id, cancellationToken);

        // Another user's job looks the same as a missing one.
        return request is not null && request.RequestedBy == Owner ? request : null;
    }

    private static AiJobDto ToDto(AIRequest request) => new()
    {
        JobId = request.Id,
        Type = request.RequestType,
        Status = AiJobStatusMapper.ToApi(request.Status),
        CreatedAt = request.CreatedAt,
        CompletedAt = request.CompletedAt,
        ErrorSummary = request.Status == AIRequestStatus.Failed ? request.ErrorMessage : null,
        ResultUrl = request.Status == AIRequestStatus.Completed ? $"/api/v1/ai/jobs/{request.Id}/result" : null
    };

    private static string? CheckPeriod(DateOnly? from, DateOnly? to)
    {
        if (from is null || to is null)
            return AiJobErrors.PeriodRequired;

        if (from > to)
            return AiJobErrors.InvalidPeriod;

        if (to.Value.DayNumber - from.Value.DayNumber > MaximumPeriodDays)
            return AiJobErrors.PeriodTooLong;

        return null;
    }

    private static Task<GenericResult<AiJobAcceptedDto>> Fail(string error) =>
        Task.FromResult(GenericResult<AiJobAcceptedDto>.Failure(error));
}
