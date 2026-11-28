using ERP.Application.Repositories.Billing;
using ERP.Domain.Entities.Billing;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories.Billing;

/// <summary>
/// EF Core implementation of <see cref="IPaymentRepository"/>.
/// </summary>
public sealed class PaymentRepository : GenericRepository<Payment>, IPaymentRepository
{
    private readonly FinoraDbContext _context;

    public PaymentRepository(FinoraDbContext context) : base(context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public Task<Payment?> GetWithInvoiceForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return _context.Payments
            .Include(p => p.Invoice)
                .ThenInclude(i => i.Payments)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }
}
