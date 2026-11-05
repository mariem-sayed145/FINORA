using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Services;

namespace ERP.Application.Services.Interfaces.Services;

public interface IServiceServices
{
    Task<PaginatedList<ServiceDto>> GetAllAsync(
        GetServicesQueryDto query,
        CancellationToken cancellationToken = default);
    
    Task<GenericResult<ServiceDto>> CreateAsync(
        CreateServiceDto dto,
        CancellationToken cancellationToken = default);

    Task<GenericResult<ServiceDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<GenericResult<ServiceDto>> UpdateAsync(
        Guid id,
        UpdateServiceDto dto,
        CancellationToken cancellationToken = default);
    
    Task<GenericResult<ServiceDto>> ActivateAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<GenericResult<ServiceDto>> DeactivateAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
