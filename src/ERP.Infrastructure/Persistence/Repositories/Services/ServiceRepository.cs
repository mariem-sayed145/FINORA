using ERP.Application.Repositories.Services;
using ERP.Domain.Entities.Services;
using ERP.Infrastructure.Persistence.Context;

namespace ERP.Infrastructure.Persistence.Repositories.Services;

public sealed class ServiceRepository : GenericRepository<Service>, IServiceRepository
{
    public ServiceRepository(FinoraDbContext context) : base(context)
    {
    }
}
