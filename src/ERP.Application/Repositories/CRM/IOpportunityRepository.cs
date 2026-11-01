using System.Linq.Expressions;
using ERP.Application.Common.Models;
using ERP.Domain.Entities.CRM;
using ERP.Domain.Entities.Services;

namespace ERP.Application.Repositories.CRM;

public interface IOpportunityRepository :  IGenericRepository<Opportunity>
{
    Task<PaginatedList<Opportunity>> GetPaginatedWithServiceInterestsAsync
    ( int pageNumber, int pageSize,
        Expression<Func<Opportunity , bool>>? predicate = null,
        Func<IQueryable<Opportunity>, IOrderedQueryable<Opportunity>>? orderBy = null,
        CancellationToken cancellationToken = default
        );
    
    Task<IReadOnlyList<Service>> GetServicesByIdsAsync(
        IReadOnlyCollection<Guid> serviceIds,
        CancellationToken cancellationToken = default);
    
    Task<Opportunity?>  GetOpportunityByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);
    
    Task<Opportunity?> GetOpportunityByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default);
    
    Task<Opportunity?> GetOpportunityWithLeadAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}