using ERP.Domain.Entities.Accounting;

namespace ERP.Application.Repositories.Accounting;

public interface IAccountRepository : IGenericRepository<Account>
{
    /// <summary>True when any posted (or reversed) journal line uses the account.</summary>
    Task<bool> HasPostedLinesAsync(Guid accountId, CancellationToken cancellationToken = default);

    /// <summary>True when any Draft journal entry has a line on the account.</summary>
    Task<bool> HasDraftLinesAsync(Guid accountId, CancellationToken cancellationToken = default);

    /// <summary>
    /// True when making <paramref name="newParentId"/> the parent of <paramref name="accountId"/> would create a
    /// loop, which means the new parent is the account itself or one of its descendants.
    /// </summary>
    Task<bool> WouldCreateCycleAsync(Guid accountId, Guid newParentId, CancellationToken cancellationToken = default);
}
