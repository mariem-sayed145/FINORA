using System.Linq.Expressions;
using ERP.Application.Common.Models;
using ERP.Domain.Common;

namespace ERP.Application.Repositories;

public interface IGenericRepository<TEntity> where TEntity : Entity
{
    Task<TEntity?> GetByIdAsync(
        Guid id, 
        CancellationToken cancellationToken = default);

    Task<TEntity?> GetByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default);
    
    Task<TEntity?> FindAsync(
        Expression<Func<TEntity, bool>> predicate, 
        CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<TEntity>> GetAllAsync(
        Expression<Func<TEntity, bool>>? predicate = null,
        Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
        CancellationToken cancellationToken = default);

    Task<PaginatedList<TEntity>> GetAllAsync(
        int pageNumber,
        int pageSize
        , Expression<Func<TEntity, bool>>? predicate = null,
        Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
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

    void SetOriginalRowVersion(TEntity entity, byte[] rowVersion);
    
    Task<int> SaveChangesAsync
        (CancellationToken cancellationToken = default);

}
