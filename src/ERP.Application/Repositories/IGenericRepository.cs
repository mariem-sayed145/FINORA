using System.Linq.Expressions;
using ERP.Application.Common.Models;
using ERP.Domain.Common;

namespace ERP.Application.Repositories;

public interface IGenericRepository<TEntity> where TEntity : Entity
{
    Task<TEntity?> GetByIdAsync(
        Guid id, 
        CancellationToken cancellationToken = default);
    
    Task<TEntity?> FindAsync(
        Expression<Func<TEntity, bool>> predicate, 
        CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<TEntity>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<PaginatedList<TEntity>> GetAllAsync(
        int pageNumber,
        int pageSize
        , Expression<Func<TEntity, bool>>? predicate = null,
        CancellationToken cancellationToken = default
    );
    
    Task AddAsync(
        TEntity entity, 
        CancellationToken cancellationToken = default);


    Task AddRangeAsync(
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default
    );

    void Update(TEntity entity);
    
    Task<int> SaveChangesAsync
        (CancellationToken cancellationToken = default);

}