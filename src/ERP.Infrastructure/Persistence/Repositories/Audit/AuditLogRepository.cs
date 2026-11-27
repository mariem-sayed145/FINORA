using ERP.Application.Repositories.Audit;
using ERP.Domain.Entities.Audit;
using ERP.Infrastructure.Persistence.Context;

namespace ERP.Infrastructure.Persistence.Repositories.Audit;

public sealed class AuditLogRepository : GenericRepository<AuditLog>, IAuditLogRepository
{
    public AuditLogRepository(FinoraDbContext context) : base(context)
    {
    }
}
