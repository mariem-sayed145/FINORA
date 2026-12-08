using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.AI;
using ERP.Application.DTOs.BackgroundProcessing;

namespace ERP.Application.Services.Interfaces.AI;

/// <summary>Submits advisory AI requests and retrieves the caller's job results.</summary>
public interface IAiRequestServices
{
    /// <summary>Gets whether the configured Gemini provider can accept requests.</summary>
    bool IsConfigured { get; }

    /// <summary>Validates and queues an AI request for background processing.</summary>
    /// <param name="requestType">Supported AI capability identifier.</param>
    /// <param name="request">Validated capability-specific request DTO.</param>
    /// <param name="correlationId">Optional request correlation identifier.</param>
    /// <param name="cancellationToken">Cancels enqueueing.</param>
    /// <returns>The queued job or a domain error.</returns>
    Task<GenericResult<JobDto>> SubmitAsync(
        string requestType, object request, string? correlationId, CancellationToken cancellationToken = default);

    /// <summary>Lists the authenticated caller's AI jobs.</summary>
    /// <param name="query">Filtering, sorting, and paging options.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>A page of AI jobs.</returns>
    Task<PaginatedList<JobDto>> GetAllAsync(GetJobsQueryDto query, CancellationToken cancellationToken = default);

    /// <summary>Gets the status of an AI job owned by the authenticated caller.</summary>
    /// <param name="id">AI job identifier.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The job status or a not-found error.</returns>
    Task<GenericResult<JobDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Gets a completed result for an AI job owned by the authenticated caller.</summary>
    /// <param name="id">AI job identifier.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The result or a job-state error.</returns>
    Task<GenericResult<AiResultDto>> GetResultAsync(Guid id, CancellationToken cancellationToken = default);
}
