using ERP.Application.Repositories.AI;
using ERP.Domain.Entities.AI;
using ERP.Domain.Enums;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories.AI;

public class AiRequestRepository : IAiRequestRepository
{
    private readonly FinoraDbContext _context;

    public AiRequestRepository(FinoraDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(AIRequest request, CancellationToken cancellationToken = default) =>
        await _context.Set<AIRequest>().AddAsync(request, cancellationToken);

    public Task<AIRequest?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Set<AIRequest>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<AIRequest?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Set<AIRequest>().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<AIRequest> Items, int TotalCount)> ListAsync(
        Guid requestedBy,
        string? type,
        AIRequestStatus? status,
        DateTime? createdFrom,
        DateTime? createdTo,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Set<AIRequest>().AsNoTracking().Where(x => x.RequestedBy == requestedBy);

        if (!string.IsNullOrEmpty(type))
            query = query.Where(x => x.RequestType == type);

        if (status is { } wantedStatus)
            query = query.Where(x => x.Status == wantedStatus);

        if (createdFrom is { } from)
            query = query.Where(x => x.CreatedAt >= from);

        if (createdTo is { } to)
            query = query.Where(x => x.CreatedAt <= to);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<Guid?> ClaimNextPendingAsync(CancellationToken cancellationToken = default)
    {
        var set = _context.Set<AIRequest>();

        var candidateId = await set
            .AsNoTracking()
            .Where(x => x.Status == AIRequestStatus.Pending)
            .OrderBy(x => x.CreatedAt)
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (candidateId is not { } id)
            return null;

        // The condition on Status makes the claim safe if two workers pick the same row: only one update succeeds.
        var claimed = await set
            .Where(x => x.Id == id && x.Status == AIRequestStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, AIRequestStatus.Processing), cancellationToken);

        return claimed == 1 ? id : null;
    }

    public Task<int> RequeueInterruptedAsync(CancellationToken cancellationToken = default) =>
        _context.Set<AIRequest>()
            .Where(x => x.Status == AIRequestStatus.Processing)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, AIRequestStatus.Pending), cancellationToken);

    public async Task AddResultAsync(AIResult result, CancellationToken cancellationToken = default) =>
        await _context.Set<AIResult>().AddAsync(result, cancellationToken);

    public Task<AIResult?> GetResultAsync(Guid requestId, CancellationToken cancellationToken = default) =>
        _context.Set<AIResult>().AsNoTracking().FirstOrDefaultAsync(x => x.AIRequestId == requestId, cancellationToken);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);
}
