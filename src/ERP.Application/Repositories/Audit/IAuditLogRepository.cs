using ERP.Application.Repositories;
using ERP.Domain.Entities.Audit;

namespace ERP.Application.Repositories.Audit;

public interface IAuditLogRepository : IGenericRepository<AuditLog>
{
}
