using ERP.Domain.Entities.Services;
using ERP.Application.Repositories;

namespace ERP.Application.Repositories.Services;

public interface IServiceContractRepository : IGenericRepository<ContractService>
{
    Task<IReadOnlyList<ContractService>> GetByContractIdAsync(
        Guid contractId,
        CancellationToken cancellationToken = default);

    Task<ContractService?> GetByIdAndContractAsync(
        Guid contractId,
        Guid contractedServiceId,
        bool tracked = false,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsForContractAsync(
        Guid contractId,
        Guid serviceId,
        Guid? excludedContractedServiceId = null,
        CancellationToken cancellationToken = default);

    void Remove(ContractService contractedService);
}
