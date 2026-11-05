using ERP.Application.Common.Results;
using ERP.Application.DTOs.Services;

namespace ERP.Application.Services.Interfaces.Services;

public interface IServiceContractServices
{
    Task<GenericResult<IReadOnlyList<ContractedServiceDto>>> GetAllAsync(
        Guid contractId,
        CancellationToken cancellationToken = default);

    Task<GenericResult<ContractedServiceDto>> CreateAsync(
        Guid contractId,
        CreateContractedServiceDto dto,
        CancellationToken cancellationToken = default);

    Task<GenericResult<ContractedServiceDto>> GetByIdAsync(
        Guid contractId,
        Guid contractedServiceId,
        CancellationToken cancellationToken = default);

    Task<GenericResult<ContractedServiceDto>> UpdateAsync(
        Guid contractId,
        Guid contractedServiceId,
        UpdateContractedServiceDto dto,
        CancellationToken cancellationToken = default);

    Task<GenericResult<bool>> DeleteAsync(
        Guid contractId,
        Guid contractedServiceId,
        CancellationToken cancellationToken = default);

    Task<GenericResult<ContractedServiceDto>> CancelAsync(
        Guid contractId,
        Guid contractedServiceId,
        CancelContractedServiceDto request,
        CancellationToken cancellationToken = default);
}
