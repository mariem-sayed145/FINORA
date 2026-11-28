using AutoMapper;
using ERP.Application.DTOs.BackgroundProcessing;
using ERP.Domain.Entities.BackgroundProcessing;

namespace ERP.Application.Mapping.BackgroundProcessing;

/// <summary>
/// AutoMapper profile for the background job read model.
/// </summary>
public sealed class BackgroundJobMappingProfile : Profile
{
    public BackgroundJobMappingProfile()
    {
        CreateMap<BackgroundJob, JobDto>()
            .ForMember(dest => dest.Type,
                opt => opt.MapFrom(src => src.JobType))
            .ForMember(dest => dest.RequestedBy,
                opt => opt.MapFrom(src => src.RequestedByUserId))
            .ForMember(dest => dest.ParametersSummary,
                opt => opt.MapFrom(src => src.Payload))
            .ForMember(dest => dest.ErrorSummary,
                opt => opt.MapFrom(src => src.ErrorMessage))
            // Result availability is decided by the service, which owns the
            // status mapping and therefore knows what "completed" means here.
            .ForMember(dest => dest.ResultAvailable, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.Ignore());
    }
}
