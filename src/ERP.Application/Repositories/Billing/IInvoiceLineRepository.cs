using ERP.Domain.Entities.Billing;

namespace ERP.Application.Repositories.Billing;

/// <summary>
/// Persistence contract for <see cref="InvoiceLine"/>.
/// </summary>
/// <remarks>
/// Line operations normally travel through the owning invoice aggregate; this
/// repository exists for direct reads (listing and lookups).
/// </remarks>
public interface IInvoiceLineRepository : IGenericRepository<InvoiceLine>
{
}
