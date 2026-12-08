using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.BackgroundProcessing;

namespace ERP.Application.Services.Interfaces.BackgroundProcessing;

/// <summary>
/// Use cases for inspecting and cancelling background jobs
/// (SRS-FR-083, SRS-BG-001..007).
/// </summary>
/// <remarks>
/// Every operation is scoped to the requesting user: a job that belongs to
/// someone else is reported as not found so its existence never leaks
/// (API §28 scope: self).
/// </remarks>
public interface IBackgroundJobServices
{
    Task<GenericResult<JobDto>> EnqueueAsync(
        Guid userId, string jobType, string payload, string? correlationId,
        CancellationToken cancellationToken = default);

    /// <summary>Lists the caller's jobs with filtering and pagination (E191).</summary>
    Task<PaginatedList<JobDto>> GetAllAsync(
        Guid userId,
        GetJobsQueryDto query,
        CancellationToken cancellationToken = default);

    /// <summary>Returns one of the caller's jobs (E192).</summary>
    Task<GenericResult<JobDto>> GetByIdAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Returns the result of a completed job (E193).</summary>
    Task<GenericResult<JobResultDto>> GetResultAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Cancels a queued or running job (E194).</summary>
    Task<GenericResult<JobDto>> CancelAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken = default);
}
