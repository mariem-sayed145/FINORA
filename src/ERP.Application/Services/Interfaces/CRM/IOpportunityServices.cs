using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.CRM;

namespace ERP.Application.Services.Interfaces.CRM;

public interface IOpportunityServices
{
    Task<PaginatedList<OpportunityDto>> GetAllAsync(
        GetOpportunitiesQueryDto queryDto,
        CancellationToken cancellationToken = default
    );

    Task<GenericResult<OpportunityDto>>
        CreateAsync(CreateOpportunityDto dto, CancellationToken cancellationToken = default);
    
    Task<GenericResult<OpportunityDto>> 
        GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<GenericResult<OpportunityDto>> UpdateAsync(Guid id, UpdateOpportunityDto dto,
        CancellationToken cancellationToken = default);
    
    Task<GenericResult<OpportunityDto>> MoveStageAsync(
        Guid id,
        MoveOpportunityStageDto dto,
        CancellationToken cancellationToken = default);
    
    Task<GenericResult<OpportunityDto>> MarkWonAsync(Guid id,
        string? version,
        CancellationToken cancellationToken = default);
    
    Task<GenericResult<OpportunityDto>> MarkLostAsync(
        Guid id,
        string? reason,
        string? version,
        CancellationToken cancellationToken = default);

    Task<GenericResult<IReadOnlyList<ClientMatchDto>>> GetClientMatchesAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default
    );

    Task<GenericResult<ConversionResultDto>> ConvertToClientAsync(
        Guid opportunityId,
        ConvertOpportunityDto request,
        CancellationToken cancellationToken = default);

}
