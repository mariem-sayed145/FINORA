using ERP.Application.Repositories.Billing;
using ERP.Domain.Entities.Billing;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories.Billing;

/// <summary>
/// EF Core implementation of <see cref="IInvoiceRepository"/>.
/// </summary>
public sealed class InvoiceRepository : GenericRepository<Invoice>, IInvoiceRepository
{
    private readonly FinoraDbContext _context;

    public InvoiceRepository(FinoraDbContext context) : base(context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public Task<Invoice?> GetWithDetailsForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return _context.Invoices
            .Include(i => i.Lines)
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public Task<Invoice?> GetWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return _context.Invoices
            .AsNoTracking()
            .Include(i => i.Lines)
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
    }
}
