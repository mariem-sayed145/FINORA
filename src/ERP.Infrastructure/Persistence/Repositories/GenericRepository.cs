using System.Linq.Expressions;
using ERP.Application.Common.Models;
using ERP.Application.Repositories;
using ERP.Domain.Common;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories;

public class GenericRepository<TEntity> : IGenericRepository<TEntity>
        where TEntity : Entity
{
        private readonly FinoraDbContext _context;
        private readonly DbSet<TEntity> _dbSet;

        public GenericRepository(FinoraDbContext context)
        {
                _context = context;
                _dbSet = _context.Set<TEntity>();
        }


        public async Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
                return await _dbSet.AsNoTracking()
                        .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        }

        public async Task<TEntity?> FindAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
        {
                ArgumentNullException.ThrowIfNull(predicate);
                
                return await _dbSet.AsNoTracking()
                        .FirstOrDefaultAsync(predicate, cancellationToken);
        }

        public async Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default)
        {
                return await _dbSet.AsNoTracking()
                        .ToListAsync(cancellationToken); 
        }

        public async Task<PaginatedList<TEntity>> GetAllAsync(
                int pageNumber, int pageSize,
                Expression<Func<TEntity, bool>>? predicate = null,
                CancellationToken cancellationToken = default)
        {
                ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, 1);
                ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
                
                IQueryable<TEntity> query = _dbSet.AsNoTracking();

                if (predicate is not null)
                { 
                        query = query.Where(predicate);
                }
                var totalCount = await query.CountAsync(cancellationToken);
                
                var items = await query
                        .Skip((pageNumber - 1) * pageSize)
                        .Take(pageSize).ToListAsync(cancellationToken);
                
                return new PaginatedList<TEntity>(
                        items:items 
                        , totalCount: totalCount ,
                        pageNumber: pageNumber ,
                        pageSize: pageSize  );
                
        }

        public async Task AddAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
                ArgumentNullException.ThrowIfNull(entity);
                
                await _dbSet.AddAsync(entity, cancellationToken);
        }

        public async Task AddRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
        {
               ArgumentNullException.ThrowIfNull(entities);
               
               await  _dbSet.AddRangeAsync(entities, cancellationToken); 
        }
        
        public void Update(TEntity entity)
        {
                ArgumentNullException.ThrowIfNull(entity);
                
                _dbSet.Update(entity);
        }

        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
                return  await _context.SaveChangesAsync(cancellationToken);
        }
}