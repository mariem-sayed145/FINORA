using ERP.Application.Common.Results;
using ERP.Application.DTOs.AI;
using ERP.Application.Services.Implementations.AI;

namespace ERP.Application.Services.Interfaces.AI;

public interface IAiAnalysisExecutor
{
    /// <summary>
    /// Runs one AI analysis on a context the backend already built and returns the result with facts and
    /// commentary kept apart. It writes nothing to the database and changes no business data (SRS-AI-009).
    /// </summary>
    Task<GenericResult<AiResultDto>> ExecuteAsync(
        Guid jobId,
        AiContext context,
        CancellationToken cancellationToken = default);
}
