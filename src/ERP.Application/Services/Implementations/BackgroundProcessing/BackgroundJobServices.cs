using System.Linq.Expressions;
using AutoMapper;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.BackgroundProcessing;
using ERP.Application.Repositories.BackgroundProcessing;
using ERP.Application.Services.Interfaces.BackgroundProcessing;
using ERP.Domain.Entities.BackgroundProcessing;

namespace ERP.Application.Services.Implementations.BackgroundProcessing;

/// <summary>
/// Default implementation of <see cref="IBackgroundJobServices"/>.
/// </summary>
/// <remarks>
/// Storage keeps the entity's own status values (<c>Pending</c>,
/// <c>Processing</c>, <c>Completed</c>, <c>Failed</c>, <c>Cancelled</c>) while the
/// API exposes the SRS lifecycle names (Queued, Running, Succeeded, Failed,
/// Cancelled). The translation lives here so no schema change is needed.
/// </remarks>
public sealed class BackgroundJobServices : IBackgroundJobServices
{
    private const string Pending = "Pending";
    private const string Processing = "Processing";
    private const string Completed = "Completed";
    private const string Failed = "Failed";
    private const string Cancelled = "Cancelled";

    /// <summary>API-facing status names accepted in filters.</summary>
    public static readonly string[] ApiStatuses =
        ["Queued", "Running", "Succeeded", "Failed", "Cancelled"];

    private readonly IBackgroundJobRepository _repository;
    private readonly IMapper _mapper;

    public BackgroundJobServices(
        IBackgroundJobRepository repository,
        IMapper mapper)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    /// <inheritdoc />
    public async Task<PaginatedList<JobDto>> GetAllAsync(
        Guid userId,
        GetJobsQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var page = await _repository.GetAllAsync(
            query.PageNumber,
            query.PageSize,
            BuildPredicate(userId, query),
            items => ApplySorting(items, query.SortBy, query.Descending),
            cancellationToken);

        return new PaginatedList<JobDto>(
            page.Items.Select(Map).ToList(),
            page.TotalCount,
            page.PageNumber,
            page.PageSize);
    }

    public async Task<GenericResult<JobDto>> EnqueueAsync(
        Guid userId, string jobType, string payload, string? correlationId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(jobType) || string.IsNullOrWhiteSpace(payload))
            throw new ArgumentException("A job type and payload are required.");

        var job = new BackgroundJob
        {
            Id = Guid.NewGuid(),
            RequestedByUserId = userId,
            JobType = jobType,
            Status = Pending,
            Payload = payload,
            CorrelationId = correlationId,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.AddAsync(job, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
        return GenericResult<JobDto>.Success(Map(job));
    }

    /// <inheritdoc />
    public async Task<GenericResult<JobDto>> GetByIdAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var job = await FindOwnedAsync(userId, id, cancellationToken);

        return job is null
            ? GenericResult<JobDto>.Failure(BackgroundJobErrors.NotFound)
            : GenericResult<JobDto>.Success(Map(job));
    }

    /// <inheritdoc />
    public async Task<GenericResult<JobResultDto>> GetResultAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var job = await FindOwnedAsync(userId, id, cancellationToken);

        if (job is null)
            return GenericResult<JobResultDto>.Failure(BackgroundJobErrors.NotFound);

        if (job.Status is Pending or Processing)
            return GenericResult<JobResultDto>.Failure(BackgroundJobErrors.NotCompleted);

        if (job.Status is not Completed)
            return GenericResult<JobResultDto>.Failure(BackgroundJobErrors.NoResultAvailable);

        return GenericResult<JobResultDto>.Success(new JobResultDto
        {
            JobId = job.Id,
            Type = job.JobType,
            Result = job.Payload,
            CompletedAt = job.CompletedAt
        });
    }

    /// <inheritdoc />
    public async Task<GenericResult<JobDto>> CancelAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var job = await _repository.GetByIdForUpdateAsync(id, cancellationToken);

        // Another user's job is reported as missing, never as forbidden.
        if (job is null || job.RequestedByUserId != userId)
            return GenericResult<JobDto>.Failure(BackgroundJobErrors.NotFound);

        // Naturally idempotent: cancelling an already cancelled job succeeds.
        if (job.Status == Cancelled)
            return GenericResult<JobDto>.Success(Map(job));

        if (job.Status is not (Pending or Processing))
            return GenericResult<JobDto>.Failure(BackgroundJobErrors.AlreadyFinished);

        job.Status = Cancelled;
        job.CompletedAt = DateTime.UtcNow;

        await _repository.SaveChangesAsync(cancellationToken);

        return GenericResult<JobDto>.Success(Map(job));
    }

    // ---------------------------------------------------------------- helpers

    private async Task<BackgroundJob?> FindOwnedAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken)
    {
        var job = await _repository.GetByIdAsync(id, cancellationToken);

        return job is not null && job.RequestedByUserId == userId
            ? job
            : null;
    }

    /// <summary>
    /// Maps a stored job to its DTO and translates the internal status into the
    /// API lifecycle name.
    /// </summary>
    private JobDto Map(BackgroundJob job)
    {
        var dto = _mapper.Map<JobDto>(job);

        return new JobDto
        {
            Id = dto.Id,
            Type = dto.Type,
            Status = ToApiStatus(job.Status),
            RequestedBy = dto.RequestedBy,
            ParametersSummary = dto.ParametersSummary,
            CreatedAt = dto.CreatedAt,
            StartedAt = dto.StartedAt,
            CompletedAt = dto.CompletedAt,
            ResultAvailable = job.Status == Completed && !string.IsNullOrWhiteSpace(job.Payload),
            ErrorSummary = dto.ErrorSummary,
            CorrelationId = dto.CorrelationId
        };
    }

    private static string ToApiStatus(string storedStatus) =>
        storedStatus switch
        {
            Pending => "Queued",
            Processing => "Running",
            Completed => "Succeeded",
            Failed => "Failed",
            Cancelled => "Cancelled",
            _ => storedStatus
        };

    /// <summary>
    /// Translates an API-facing status back to the value stored in the column.
    /// </summary>
    private static string? ToStoredStatus(string? apiStatus) =>
        apiStatus?.Trim().ToLowerInvariant() switch
        {
            "queued" => Pending,
            "running" => Processing,
            "succeeded" => Completed,
            "failed" => Failed,
            "cancelled" => Cancelled,
            _ => null
        };

    private static Expression<Func<BackgroundJob, bool>> BuildPredicate(
        Guid userId,
        GetJobsQueryDto query)
    {
        var type = string.IsNullOrWhiteSpace(query.Type)
            ? null
            : query.Type.Trim();

        var status = ToStoredStatus(query.Status);

        return job =>
            job.RequestedByUserId == userId &&
            (type == null || job.JobType == type) &&
            (status == null || job.Status == status) &&
            (!query.CreatedFrom.HasValue || job.CreatedAt >= query.CreatedFrom.Value) &&
            (!query.CreatedTo.HasValue || job.CreatedAt <= query.CreatedTo.Value);
    }

    private static IOrderedQueryable<BackgroundJob> ApplySorting(
        IQueryable<BackgroundJob> jobs,
        string? sortBy,
        bool descending)
    {
        // Secondary key on Id keeps paging deterministic when timestamps collide.
        return (sortBy?.Trim().ToLowerInvariant(), descending) switch
        {
            ("status", false) =>
                jobs.OrderBy(j => j.Status).ThenBy(j => j.Id),
            ("status", true) =>
                jobs.OrderByDescending(j => j.Status).ThenByDescending(j => j.Id),

            ("createdat", false) =>
                jobs.OrderBy(j => j.CreatedAt).ThenBy(j => j.Id),

            _ =>
                jobs.OrderByDescending(j => j.CreatedAt).ThenByDescending(j => j.Id)
        };
    }
}
