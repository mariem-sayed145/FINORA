using ERP.Application.Repositories.CRM;
using ERP.Domain.Entities.CRM;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories.CRM;

public class CrmActivityRepository : GenericRepository<CrmActivity>, ICrmActivityRepository
{
    private readonly FinoraDbContext _context;

    public CrmActivityRepository(FinoraDbContext context) : base(context)
    {
        _context = context;
    }

    public Task<bool> ParentExistsAsync(
        string entityType,
        Guid entityId,
        CancellationToken cancellationToken = default)
    {
        return entityType.Trim().ToLowerInvariant() switch
        {
            "lead" => _context.Leads.AnyAsync(x => x.Id == entityId, cancellationToken),
            "opportunity" => _context.Opportunities.AnyAsync(x => x.Id == entityId, cancellationToken),
            "client" => _context.Clients.AnyAsync(x => x.Id == entityId, cancellationToken),
            _ => Task.FromResult(false)
        };
    }
}
