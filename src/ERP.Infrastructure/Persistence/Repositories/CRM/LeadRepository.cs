using ERP.Application.Repositories.CRM;
using ERP.Domain.Entities.CRM;
using ERP.Infrastructure.Persistence.Context;

namespace ERP.Infrastructure.Persistence.Repositories.CRM;

public class LeadRepository : GenericRepository<Lead>
    ,ILeadRepository
{
    public LeadRepository(FinoraDbContext context) : base(context) 
    {
        
    }
}