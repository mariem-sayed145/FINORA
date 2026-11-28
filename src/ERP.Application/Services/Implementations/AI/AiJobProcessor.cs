using System.Text.Json;
using ERP.Application.Abstractions.AI;
using ERP.Application.Common.Errors;
using ERP.Application.Repositories.AI;
using ERP.Application.Repositories.Audit;
using ERP.Application.Services.Interfaces.AI;
using ERP.Domain.Entities.AI;
using ERP.Domain.Entities.Audit;
using ERP.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ERP.Application.Services.Implementations.AI;

/// <summary>
/// Runs one queued AI job: builds the facts, asks the AI, stores the result or the failure. It never changes
/// accounting or business data (SRS-AI-009). A job that fails is marked Failed; nothing partial is stored.
/// </summary>
public class AiJobProcessor : IAiJobProcessor
{
    /// <summary>How long a result is kept. The real retention is still TBD (SRS-AI-010).</summary>
    public static readonly TimeSpan ResultRetention = TimeSpan.FromDays(30);

    private readonly IAiRequestRepository _requests;
    private readonly IAuditLogRepository _audit;
    private readonly IAiContextBuilder _contextBuilder;
    private readonly IAiAnalysisExecutor _executor;
    private readonly IAiProvider _provider;
    private readonly TimeProvider _clock;
    private readonly ILogger<AiJobProcessor> _logger;

    public AiJobProcessor(
        IAiRequestRepository requests,
        IAuditLogRepository audit,
        IAiContextBuilder contextBuilder,
        IAiAnalysisExecutor executor,
        IAiProvider provider,
        TimeProvider clock,
        ILogger<AiJobProcessor> logger)
    {
        _requests = requests;
        _audit = audit;
        _contextBuilder = contextBuilder;
        _executor = executor;
        _provider = provider;
        _clock = clock;
        _logger = logger;
    }

    public Task<int> RequeueInterruptedAsync(CancellationToken cancellationToken = default) =>
        _requests.RequeueInterruptedAsync(cancellationToken);

    public async Task<bool> ProcessNextAsync(CancellationToken cancellationToken = default)
    {
        var id = await _requests.ClaimNextPendingAsync(cancellationToken);
        if (id is not { } jobId)
            return false;

        var request = await _requests.GetForUpdateAsync(jobId, cancellationToken);
        if (request is null)
            return true;

        string? error;
        string? resultJson = null;

        try
        {
            (error, resultJson) = await RunAsync(request, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The app is stopping. The job stays Processing and is queued again at the next start.
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "AI job {JobId} crashed", jobId);
            error = AiJobErrors.InternalError;
        }

        var now = _clock.GetUtcNow().UtcDateTime;
        request.CompletedAt = now;
        request.Provider = _provider.Name;

        if (error is null && resultJson is not null)
        {
            request.Status = AIRequestStatus.Completed;
            request.ErrorMessage = null;

            await _requests.AddResultAsync(new AIResult
            {
                AIRequestId = request.Id,
                ResultJson = resultJson,
                CreatedAt = now,
                ExpiresAt = now.Add(ResultRetention)
            }, cancellationToken);
        }
        else
        {
            request.Status = AIRequestStatus.Failed;
            request.ErrorMessage = error ?? AiJobErrors.InternalError;
        }

        await _audit.AddAsync(new AuditLog
        {
            ActorId = null,
            Action = request.Status == AIRequestStatus.Completed ? "AiJobCompleted" : "AiJobFailed",
            EntityType = nameof(AIRequest),
            EntityId = request.Id.ToString(),
            NewValues = JsonSerializer.Serialize(new { request.RequestType, Status = request.Status.ToString(), request.ErrorMessage }),
            OccurredAt = now
        }, cancellationToken);

        await _requests.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<(string? Error, string? ResultJson)> RunAsync(AIRequest request, CancellationToken cancellationToken)
    {
        var parameters = AiJobParameters.FromJson(request.InputSummary);
        if (parameters is null)
            return (AiJobErrors.InternalError, null);

        var context = await _contextBuilder.BuildAsync(request.RequestType, parameters, cancellationToken);
        if (context.IsFailure || context.Data is null)
            return (context.Error ?? AiJobErrors.InternalError, null);

        var outcome = await _executor.ExecuteAsync(request.Id, context.Data, cancellationToken);
        if (outcome.IsFailure || outcome.Data is null)
            return (outcome.Error ?? AiJobErrors.InternalError, null);

        return (null, JsonSerializer.Serialize(outcome.Data, AiJobParameters.Json));
    }
}
