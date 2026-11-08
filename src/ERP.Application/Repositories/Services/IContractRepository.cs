using System.Linq.Expressions;
using ERP.Application.Common.Models;
using ERP.Application.Repositories;
using ERP.Domain.Entities.Services;

namespace ERP.Application.Repositories.Services;

public interface IContractRepository : IGenericRepository<Contract>
{
    Task<PaginatedList<Contract>> GetPaginatedAsync(
        int pageNumber,
        int pageSize,
        Expression<Func<Contract, bool>>? predicate = null,
        Func<IQueryable<Contract>, IOrderedQueryable<Contract>>? orderBy = null,
        CancellationToken cancellationToken = default);

    Task<Contract?> GetWithServicesAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Contract?> GetWithServicesForUpdateAsync(Guid id, CancellationToken cancellationToken = default);
}
