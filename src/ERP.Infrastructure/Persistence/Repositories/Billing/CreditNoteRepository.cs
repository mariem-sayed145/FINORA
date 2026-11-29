using ERP.Application.Repositories.Billing;
using ERP.Domain.Entities.Billing;
using ERP.Infrastructure.Persistence.Context;

namespace ERP.Infrastructure.Persistence.Repositories.Billing;

/// <summary>
/// EF Core implementation of <see cref="ICreditNoteRepository"/>.
/// </summary>
public sealed class CreditNoteRepository
    : GenericRepository<CreditNote>, ICreditNoteRepository
{
    public CreditNoteRepository(FinoraDbContext context) : base(context)
    {
    }
}
