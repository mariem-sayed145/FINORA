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
}
