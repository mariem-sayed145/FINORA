using ERP.Application.Common.Models;
using ERP.Application.DTOs.Audit;
using ERP.Application.Repositories.Audit;
using ERP.Domain.Entities.Audit;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories.Audit;

/// <summary>
/// EF Core implementation of <see cref="IAuditLogRepository"/>.
/// </summary>
public sealed class AuditLogRepository : GenericRepository<AuditLog>, IAuditLogRepository
{
    private readonly FinoraDbContext _context;

    public AuditLogRepository(FinoraDbContext context) : base(context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public async Task<PaginatedList<AuditLog>> GetPagedAsync(
        GetAuditLogsQueryDto query,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var source = _context.AuditLogs.AsNoTracking();

        if (query.UserId.HasValue)
            source = source.Where(a => a.ActorId == query.UserId.Value);

        if (!string.IsNullOrWhiteSpace(query.EntityType))
        {
            var entityType = query.EntityType.Trim();
            source = source.Where(a => a.EntityType == entityType);
        }

        if (!string.IsNullOrWhiteSpace(query.EntityId))
        {
            var entityId = query.EntityId.Trim();
            source = source.Where(a => a.EntityId == entityId);
        }

        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            var action = query.Action.Trim();
            source = source.Where(a => a.Action == action);
        }

        if (query.From.HasValue)
            source = source.Where(a => a.OccurredAt >= query.From.Value);

        if (query.To.HasValue)
            source = source.Where(a => a.OccurredAt <= query.To.Value);

        if (!string.IsNullOrWhiteSpace(query.CorrelationId))
        {
            var correlationId = query.CorrelationId.Trim();
            source = source.Where(a => a.CorrelationId == correlationId);
        }

        var totalCount = await source.CountAsync(cancellationToken);

        var ordered = ApplyOrdering(source, query.SortBy, query.Descending);

        var items = await ordered
            .Skip((query.PageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PaginatedList<AuditLog>(
            items,
            totalCount,
            query.PageNumber,
            pageSize);
    }

    private static IQueryable<AuditLog> ApplyOrdering(
        IQueryable<AuditLog> source,
        string? sortBy,
        bool descending)
    {
        // Stable ordering: the secondary key on Id guarantees deterministic paging
        // even when several records share the same timestamp.
        return (sortBy?.Trim().ToLowerInvariant(), descending) switch
        {
            ("action", false) => source.OrderBy(a => a.Action).ThenBy(a => a.Id),
            ("action", true) => source.OrderByDescending(a => a.Action).ThenByDescending(a => a.Id),

            ("entitytype", false) => source.OrderBy(a => a.EntityType).ThenBy(a => a.Id),
            ("entitytype", true) => source.OrderByDescending(a => a.EntityType).ThenByDescending(a => a.Id),

            ("occurredat", false) => source.OrderBy(a => a.OccurredAt).ThenBy(a => a.Id),
            _ => source.OrderByDescending(a => a.OccurredAt).ThenByDescending(a => a.Id)
        };
    }
}
