using ERP.Application.Repositories.CRM;
using ERP.Domain.Entities.CRM;
using ERP.Infrastructure.Persistence.Context;

namespace ERP.Infrastructure.Persistence.Repositories.CRM;

public class ClientRepository : GenericRepository<Client>,IClientRepository
{

    public ClientRepository(FinoraDbContext context) : base(context)
    {
    }
}