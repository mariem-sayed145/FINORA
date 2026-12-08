using ERP.Application.Repositories.AI;
using ERP.Application.Common.Models;
using ERP.Application.DTOs.BackgroundProcessing;
using ERP.Domain.Entities.AI;
using ERP.Domain.Entities.BackgroundProcessing;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories.AI;

/// <summary>EF Core persistence for AI request audits and associated jobs.</summary>
public class AiRequestRepository : IAiRequestRepository
{
    private static readonly string[] AiJobTypes =
    ["AiFinancialAnalysis", "AiAnomalyDetection", "AiCashFlowForecast", "AiReportSummary"];

    private readonly FinoraDbContext _context;

    /// <summary>Creates the repository with the FINORA persistence context.</summary>
    /// <param name="context">Database context.</param>
    public AiRequestRepository(FinoraDbContext context) => _context = context;

    /// <inheritdoc />
    public async Task EnqueueAsync(AIRequest request, BackgroundJob job, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        _context.AIRequests.Add(request);
        _context.BackgroundJobs.Add(job);
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PaginatedList<BackgroundJob>> GetJobsAsync(
        Guid userId, GetJobsQueryDto query, CancellationToken cancellationToken = default)
    {
        var types = query.Type is null ? AiJobTypes : AiJobTypes.Where(type =>
            type.Equals(query.Type, StringComparison.OrdinalIgnoreCase)).ToArray();
        var statuses = query.Status?.Trim().ToLowerInvariant() switch
        {
            "queued" => "Pending",
            "running" => "Processing",
            "succeeded" => "Completed",
            "failed" => "Failed",
            "cancelled" => "Cancelled",
            _ => null
        };
        var jobs = _context.BackgroundJobs.AsNoTracking().Where(job =>
            job.RequestedByUserId == userId && types.Contains(job.JobType) &&
            (statuses == null || job.Status == statuses) &&
            (!query.CreatedFrom.HasValue || job.CreatedAt >= query.CreatedFrom.Value) &&
            (!query.CreatedTo.HasValue || job.CreatedAt <= query.CreatedTo.Value));

        var totalCount = await jobs.CountAsync(cancellationToken);
        var sorted = query.SortBy.Equals("status", StringComparison.OrdinalIgnoreCase)
            ? (query.Descending ? jobs.OrderByDescending(job => job.Status).ThenByDescending(job => job.Id)
                : jobs.OrderBy(job => job.Status).ThenBy(job => job.Id))
            : (query.Descending ? jobs.OrderByDescending(job => job.CreatedAt).ThenByDescending(job => job.Id)
                : jobs.OrderBy(job => job.CreatedAt).ThenBy(job => job.Id));
        var items = await sorted.Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize).ToListAsync(cancellationToken);

        return new PaginatedList<BackgroundJob>(items, totalCount, query.PageNumber, query.PageSize);
    }

    /// <inheritdoc />
    public Task<BackgroundJob?> GetReportJobAsync(Guid userId, Guid jobId, CancellationToken cancellationToken = default) =>
        _context.BackgroundJobs.AsNoTracking().FirstOrDefaultAsync(
            job => job.Id == jobId && job.RequestedByUserId == userId && job.JobType == "ReportGeneration",
            cancellationToken);
}
