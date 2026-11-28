using ERP.Application.Abstractions.AI;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.AI;
using ERP.Application.Services.Interfaces.AI;
using Microsoft.Extensions.Logging;

namespace ERP.Application.Services.Implementations.AI;

/// <summary>
/// Turns a prepared context into an AI result: prompt, provider call with timeout and retries, answer check.
/// The logs hold ids, counts and fingerprints only, never the prompt, the question or the answer.
/// </summary>
public class AiAnalysisExecutor : IAiAnalysisExecutor
{
    private const string NoDataSummary =
        "There is not enough data in the selected scope to give a useful analysis.";

    private readonly IAiProvider _provider;
    private readonly AiExecutionOptions _options;
    private readonly TimeProvider _clock;
    private readonly ILogger<AiAnalysisExecutor> _logger;

    public AiAnalysisExecutor(
        IAiProvider provider,
        AiExecutionOptions options,
        TimeProvider clock,
        ILogger<AiAnalysisExecutor> logger)
    {
        _provider = provider;
        _options = options;
        _clock = clock;
        _logger = logger;
    }

    public async Task<GenericResult<AiResultDto>> ExecuteAsync(
        Guid jobId,
        AiContext context,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "AI job {JobId} ({Type}) started with {FactCount} facts, question {Question}, provider {Provider}",
            jobId, context.Type, context.Facts.Count, AiLogSanitizer.Describe(context.Question), _provider.Name);

        var limitations = (context.Limitations ?? []).ToList();

        // Without facts there is nothing to comment on, so the provider is not called.
        if (context.Facts.Count == 0)
        {
            limitations.Add("No calculated facts were available for the selected scope.");
            return GenericResult<AiResultDto>.Success(BuildResult(
                jobId, context, new AiCommentaryDto { Summary = NoDataSummary }, limitations, new AiValidationDto()));
        }

        var request = AiPromptBuilder.Build(context);

        AiProviderResponse? response = null;
        for (var attempt = 0; attempt <= _options.MaxRetries; attempt++)
        {
            try
            {
                response = await CallWithTimeoutAsync(request, cancellationToken);
                break;
            }
            catch (AiProviderException exception) when (exception.IsTransient && attempt < _options.MaxRetries)
            {
                _logger.LogWarning(
                    "AI job {JobId} attempt {Attempt} failed ({Failure}), retrying",
                    jobId, attempt + 1, exception.Failure);

                var delay = TimeSpan.FromTicks(_options.BaseDelay.Ticks * (1L << attempt));
                await _options.Delay(delay, cancellationToken);
            }
            catch (AiProviderException exception)
            {
                _logger.LogError("AI job {JobId} failed ({Failure})", jobId, exception.Failure);

                return GenericResult<AiResultDto>.Failure(
                    exception.Failure == AiProviderFailure.InvalidResponse
                        ? AiErrors.InvalidResponse
                        : AiErrors.ProviderUnavailable);
            }
        }

        var outcome = AiOutputValidator.Validate(response?.Content, context, _options.ValidationMode);
        if (outcome.Error is not null || outcome.Commentary is null)
        {
            _logger.LogError(
                "AI job {JobId} answer not accepted ({Error}), flagged numbers {Flagged}",
                jobId, outcome.Error, outcome.Validation.FlaggedItems.Count);

            return GenericResult<AiResultDto>.Failure(outcome.Error ?? AiErrors.InvalidResponse);
        }

        _logger.LogInformation(
            "AI job {JobId} finished, validation {Status}, flagged numbers {Flagged}",
            jobId, outcome.Validation.Status, outcome.Validation.FlaggedItems.Count);

        return GenericResult<AiResultDto>.Success(
            BuildResult(jobId, context, outcome.Commentary, limitations, outcome.Validation));
    }

    private async Task<AiProviderResponse> CallWithTimeoutAsync(
        AiProviderRequest request,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_options.CallTimeout);

        try
        {
            return await _provider.CompleteAsync(request, timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new AiProviderException(AiProviderFailure.Timeout, "The AI provider did not answer in time.");
        }
    }

    private AiResultDto BuildResult(
        Guid jobId,
        AiContext context,
        AiCommentaryDto commentary,
        List<string> limitations,
        AiValidationDto validation)
    {
        AiPeriodDto? period = context.PeriodFrom is { } periodFrom && context.PeriodTo is { } periodTo
            ? new AiPeriodDto { From = periodFrom, To = periodTo }
            : null;

        return new AiResultDto
        {
            JobId = jobId,
            Type = context.Type,
            CalculatedFacts = context.Facts
                .Select(fact => new AiFactDto
                {
                    Label = fact.Label,
                    Value = fact.Value,
                    Period = period,
                    Source = new AiFactSourceDto { Type = fact.SourceType, Reference = fact.SourceReference }
                })
                .ToList(),
            AiCommentary = commentary,
            Limitations = limitations,
            Validation = validation,
            GeneratedAt = _clock.GetUtcNow().UtcDateTime
        };
    }
}
