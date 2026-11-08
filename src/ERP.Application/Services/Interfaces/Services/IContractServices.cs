using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Services;

namespace ERP.Application.Services.Interfaces.Services;

public interface IContractServices
{
    Task<PaginatedList<ContractDto>> GetAllAsync(
        GetContractsQueryDto query,
        CancellationToken cancellationToken = default);

    Task<GenericResult<ContractDto>> CreateAsync(
        CreateContractDto dto,
        CancellationToken cancellationToken = default);

    Task<GenericResult<ContractDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<GenericResult<ContractDto>> UpdateAsync(
        Guid id,
        UpdateContractDto dto,
        CancellationToken cancellationToken = default);

    Task<GenericResult<ContractDto>> ActivateAsync(
        Guid id,
        string? version,
        CancellationToken cancellationToken = default);
    
    Task<GenericResult<ContractDto>> SuspendAsync(
        Guid id,
        ChangeContractStatusDto request,
        CancellationToken cancellationToken = default);

    Task<GenericResult<ContractDto>> ResumeAsync(
        Guid id,
        ChangeContractStatusDto request,
        CancellationToken cancellationToken = default);

    Task<GenericResult<ContractDto>> CompleteAsync(
        Guid id,
        ChangeContractStatusDto request,
        CancellationToken cancellationToken = default);

    Task<GenericResult<ContractDto>> TerminateAsync(
        Guid id,
        TerminateContractDto request,
        CancellationToken cancellationToken = default);

    Task<GenericResult<PaginatedList<ContractChangeDto>>> GetHistoryAsync(
        Guid id,
        GetContractHistoryQueryDto query,
        CancellationToken cancellationToken = default);
}
