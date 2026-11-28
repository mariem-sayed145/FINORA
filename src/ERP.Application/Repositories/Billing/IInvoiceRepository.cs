using System.Linq.Expressions;
using ERP.Application.Common.Models;
using ERP.Domain.Entities.Billing;

namespace ERP.Application.Repositories.Billing;

/// <summary>
/// Persistence contract for <see cref="Invoice"/>.
/// </summary>
public interface IInvoiceRepository : IGenericRepository<Invoice>
{
    /// <summary>
    /// Loads an invoice together with its lines and payments, tracked so that
    /// line mutations can be persisted through the same aggregate.
    /// </summary>
    /// <param name="id">Invoice identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<Invoice?> GetWithDetailsForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads an invoice together with its lines and payments without tracking.
    /// </summary>
    /// <param name="id">Invoice identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<Invoice?> GetWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a page of invoices with their lines and payments loaded, so the
    /// derived amounts (total paid, remaining balance) are correct in list
    /// responses too.
    /// </summary>
    /// <param name="pageNumber">One-based page number.</param>
    /// <param name="pageSize">Items per page.</param>
    /// <param name="predicate">Optional filter applied before counting.</param>
    /// <param name="orderBy">Optional ordering applied after counting.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<PaginatedList<Invoice>> GetPagedWithDetailsAsync(
        int pageNumber,
        int pageSize,
        Expression<Func<Invoice, bool>>? predicate = null,
        Func<IQueryable<Invoice>, IOrderedQueryable<Invoice>>? orderBy = null,
        CancellationToken cancellationToken = default);
}
