using ERP.Application.Common.Results;
using ERP.Application.Services.Implementations.AI;

namespace ERP.Application.Services.Interfaces.AI;

public interface IAiContextBuilder
{
    /// <summary>
    /// Builds the facts for a job from the report services. The numbers are calculated here, by the backend,
    /// never by the model.
    /// </summary>
    Task<GenericResult<AiContext>> BuildAsync(
        string jobType,
        AiJobParameters parameters,
        CancellationToken cancellationToken = default);
}

public interface IAiJobProcessor
{
    /// <summary>Runs the oldest queued job, if any. Returns false when there was nothing to do.</summary>
    Task<bool> ProcessNextAsync(CancellationToken cancellationToken = default);

    /// <summary>Puts jobs interrupted by a restart back in the queue.</summary>
    Task<int> RequeueInterruptedAsync(CancellationToken cancellationToken = default);
}
