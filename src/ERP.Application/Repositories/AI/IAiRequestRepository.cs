using ERP.Application.Common.Models;
using ERP.Application.DTOs.BackgroundProcessing;
using ERP.Domain.Entities.AI;
using ERP.Domain.Entities.BackgroundProcessing;

namespace ERP.Application.Repositories.AI;

/// <summary>Persistence operations for auditable AI requests and their background jobs.</summary>
public interface IAiRequestRepository
{
    /// <summary>Atomically stores an AI request audit row and its queued background job.</summary>
    /// <param name="request">AI request audit record.</param>
    /// <param name="job">Background job to execute.</param>
    /// <param name="cancellationToken">Cancels the database operation.</param>
    Task EnqueueAsync(AIRequest request, BackgroundJob job, CancellationToken cancellationToken = default);

    /// <summary>Gets a filtered page of AI jobs owned by one user.</summary>
    /// <param name="userId">Owner of the requested jobs.</param>
    /// <param name="query">Job filters, sorting, and paging options.</param>
    /// <param name="cancellationToken">Cancels the database operation.</param>
    /// <returns>A page of matching AI jobs.</returns>
    Task<PaginatedList<BackgroundJob>> GetJobsAsync(
        Guid userId, GetJobsQueryDto query, CancellationToken cancellationToken = default);

    /// <summary>Finds a report-generation job only when it belongs to the supplied user.</summary>
    /// <param name="userId">Owner of the report job.</param>
    /// <param name="jobId">Report job identifier.</param>
    /// <param name="cancellationToken">Cancels the database operation.</param>
    /// <returns>The owned report job, or <see langword="null"/>.</returns>
    Task<BackgroundJob?> GetReportJobAsync(
        Guid userId, Guid jobId, CancellationToken cancellationToken = default);
}
