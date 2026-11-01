using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.CRM;
using ERP.Domain.Entities.CRM;

namespace ERP.Application.Services.Interfaces.CRM;

public interface ILeadServices
{
    
    Task<IReadOnlyList<LeadDto>> GetAllAsync(
        GetLeadsQueryDto query,
        CancellationToken cancellationToken = default);

    Task<PaginatedList<LeadDto>> GetAllPaginatedAsync(
        GetLeadsQueryDto query,
        CancellationToken cancellationToken = default);
    
    Task<GenericResult<LeadDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<GenericResult<LeadDto>> CreateAsync(CreateLeadDto  createLeadDto 
        , CancellationToken cancellationToken = default);
    
    Task<GenericResult<LeadDto>> UpdateAsync(
        Guid id,  UpdateLeadDto  updateLeadDto
        , CancellationToken cancellationToken = default);
    
    Task<GenericResult<LeadDto>> 
        MarkLeadContacted(Guid id, string? note, string? version
            , CancellationToken cancellationToken = default);
    
    Task<GenericResult<LeadDto>> 
        QualifyLeadAsync(Guid id, string? note, string? version,
        CancellationToken cancellationToken = default);

    Task<GenericResult<LeadDto>> DisqualifyLeadAsync(Guid id, string? reason, string? version,
        CancellationToken cancellationToken = default);
    
    Task<GenericResult<LeadDto>> ReopenLeadAsync(Guid id, string? note, string? version,
        CancellationToken cancellationToken = default);
    
    
}
