using ERP.Application.Repositories.Billing;
using ERP.Domain.Entities.Billing;
using ERP.Infrastructure.Persistence.Context;

namespace ERP.Infrastructure.Persistence.Repositories.Billing;

/// <summary>
/// EF Core implementation of <see cref="IInvoiceLineRepository"/>.
/// </summary>
public sealed class InvoiceLineRepository
    : GenericRepository<InvoiceLine>, IInvoiceLineRepository
{
    public InvoiceLineRepository(FinoraDbContext context) : base(context)
    {
    }
}
