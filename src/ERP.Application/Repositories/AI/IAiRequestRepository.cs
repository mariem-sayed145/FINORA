using ERP.Domain.Entities.AI;
using ERP.Domain.Enums;

namespace ERP.Application.Repositories.AI;

public interface IAiRequestRepository
{
    Task AddAsync(AIRequest request, CancellationToken cancellationToken = default);

    /// <summary>Read-only copy.</summary>
    Task<AIRequest?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Tracked copy, to change it.</summary>
    Task<AIRequest?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<AIRequest> Items, int TotalCount)> ListAsync(
        Guid requestedBy,
        string? type,
        AIRequestStatus? status,
        DateTime? createdFrom,
        DateTime? createdTo,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Takes the oldest Pending request and marks it Processing. Returns its id, or null when there is none.</summary>
    Task<Guid?> ClaimNextPendingAsync(CancellationToken cancellationToken = default);

    /// <summary>Puts requests left in Processing (the app stopped while working) back to Pending. Returns how many.</summary>
    Task<int> RequeueInterruptedAsync(CancellationToken cancellationToken = default);

    Task AddResultAsync(AIResult result, CancellationToken cancellationToken = default);

    Task<AIResult?> GetResultAsync(Guid requestId, CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
