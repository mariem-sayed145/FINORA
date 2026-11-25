using ERP.Domain.Entities.Billing;

namespace ERP.Application.Repositories.Billing;

/// <summary>
/// Persistence contract for <see cref="Payment"/>.
/// </summary>
public interface IPaymentRepository : IGenericRepository<Payment>
{
    /// <summary>
    /// Loads a payment together with its invoice (including the invoice's other
    /// payments) so reversal can recompute the affected balances in one unit.
    /// </summary>
    /// <param name="id">Payment identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<Payment?> GetWithInvoiceForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
