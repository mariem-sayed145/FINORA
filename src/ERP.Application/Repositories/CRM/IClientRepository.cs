using ERP.Domain.Entities.CRM;

namespace ERP.Application.Repositories.CRM;

public interface IClientRepository : IGenericRepository<Client>
{
    Task<(int ContractCount, int InvoiceCount, int OpportunityCount)> GetRelatedCountsAsync(
        Guid clientId,
        CancellationToken cancellationToken = default);

    Task<bool> HasProtectedHistoryAsync(
        Guid clientId,
        CancellationToken cancellationToken = default);
}
