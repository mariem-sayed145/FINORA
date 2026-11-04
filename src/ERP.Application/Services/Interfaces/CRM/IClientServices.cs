using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.CRM;

namespace ERP.Application.Services.Interfaces.CRM;

public interface IClientServices
{
    Task<PaginatedList<ClientDto>> GetAllAsync(
        GetClientsQueryDto query,
        CancellationToken cancellationToken = default);

    Task<GenericResult<ClientDto>> CreateAsync(CreateClientDto dto, CancellationToken cancellationToken = default);
    Task<GenericResult<ClientDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<GenericResult<ClientDto>> UpdateAsync(Guid id, UpdateClientDto dto, CancellationToken cancellationToken = default);
    Task<GenericResult<ClientDto>> ActivateAsync(Guid id, CancellationToken cancellationToken = default);
    Task<GenericResult<ClientDto>> DeactivateAsync(Guid id, CancellationToken cancellationToken = default);
    Task<GenericResult<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
