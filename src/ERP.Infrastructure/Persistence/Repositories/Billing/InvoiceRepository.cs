using System.Linq.Expressions;
using ERP.Application.Common.Models;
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

    /// <inheritdoc />
    public async Task<PaginatedList<Invoice>> GetPagedWithDetailsAsync(
        int pageNumber,
        int pageSize,
        Expression<Func<Invoice, bool>>? predicate = null,
        Func<IQueryable<Invoice>, IOrderedQueryable<Invoice>>? orderBy = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        IQueryable<Invoice> query = _context.Invoices.AsNoTracking();

        if (predicate is not null)
            query = query.Where(predicate);

        // Count before applying ordering and paging, but after the filter.
        var totalCount = await query.CountAsync(cancellationToken);

        if (orderBy is not null)
            query = orderBy(query);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            // Details are loaded so derived amounts stay correct in list responses.
            .Include(i => i.Lines)
            .Include(i => i.Payments)
            .ToListAsync(cancellationToken);

        return new PaginatedList<Invoice>(items, totalCount, pageNumber, pageSize);
    }
}
