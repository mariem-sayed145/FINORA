using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.CRM;

namespace ERP.Application.Services.Interfaces.CRM;

public interface ICrmActivityServices
{
    Task<GenericResult<CrmActivityDto>> CreateAsync(
        CreateCrmActivityDto dto,
        CancellationToken cancellationToken = default);

    Task<PaginatedList<CrmActivityDto>> GetAllAsync(
        GetCrmActivitiesQueryDto query,
        CancellationToken cancellationToken = default);

    Task<GenericResult<CrmActivityDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
