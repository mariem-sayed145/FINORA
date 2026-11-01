using System.Linq.Expressions;
using ERP.Application.Common.Models;
using ERP.Application.Repositories.CRM;
using ERP.Domain.Entities.CRM;
using ERP.Domain.Entities.Services;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories.CRM;

public class OpportunityRepository : 
    GenericRepository<Opportunity>,IOpportunityRepository
{
    private readonly FinoraDbContext _context;

    public OpportunityRepository(FinoraDbContext  context) : base(context)
    {
        _context = context;
    }
    public async Task<PaginatedList<Opportunity>> GetPaginatedWithServiceInterestsAsync(int pageNumber, int pageSize, Expression<Func<Opportunity, bool>>? predicate = null,
        Func<IQueryable<Opportunity>, IOrderedQueryable<Opportunity>>? orderBy = null, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber ,1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize ,1);

        var query = _context.Opportunities
            .AsNoTracking();

        if (predicate is not null)
            query = query.Where(predicate);

        var totalCount = await query.CountAsync(cancellationToken);

        query = query.Include(o => o.ServiceInterests);

        if (orderBy is not null)
            query = orderBy(query);

        var items =
           await query.Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);
        
        return new PaginatedList<Opportunity>(items, totalCount, pageNumber, pageSize);
    }

    public async Task<IReadOnlyList<Service>> GetServicesByIdsAsync(IReadOnlyCollection<Guid> serviceIds, CancellationToken cancellationToken = default)
    {
        return await _context.Services
            .Where(s => serviceIds.Contains(s.Id))
            .ToListAsync(cancellationToken);    }

    public async Task<Opportunity?> GetOpportunityByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Opportunities
            .AsNoTracking()
            .Include(opportunity => opportunity.ServiceInterests)
            .FirstOrDefaultAsync(opportunity => opportunity.Id == id, cancellationToken); 
    }
    public async Task<Opportunity?> GetOpportunityByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Opportunities
            .Include(opportunity => opportunity.ServiceInterests)
            .FirstOrDefaultAsync(opportunity => opportunity.Id == id, cancellationToken);
    }

    public async Task<Opportunity?> GetOpportunityWithLeadAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Opportunities
            .AsNoTracking()
            .Include(opportunity => opportunity.Lead)
            .FirstOrDefaultAsync(
                opportunity => opportunity.Id == id,
                cancellationToken);
    }
}