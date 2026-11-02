using ERP.Application.Repositories;
using ERP.Domain.Entities.CRM;

namespace ERP.Application.Repositories.CRM;

public interface ICrmActivityRepository : IGenericRepository<CrmActivity>
{
    Task<bool> ParentExistsAsync(
        string entityType,
        Guid entityId,
        CancellationToken cancellationToken = default);
}
