using AutoMapper;
using ERP.Application.DTOs.CRM;
using ERP.Domain.Entities.CRM;
using ERP.Domain.Enums;

namespace ERP.Application.Mapping.CRM;

public sealed class OpportunityMappingProfile : Profile
{
    public OpportunityMappingProfile()
    {
        CreateMap<Opportunity, OpportunityDto>()
            .ForMember(
                dest => dest.ServiceInterest,
                opt => opt.MapFrom(
                    src => src.ServiceInterests.Select(service => service.Id)))
            .ForMember(
                dest => dest.ConvertedClientId,
                opt => opt.MapFrom(src => src.ClientId))
            .ForMember(
                dest => dest.Version,
                opt => opt.MapFrom(
                    src => Convert.ToBase64String(src.RowVersion)));
        
        CreateMap<CreateOpportunityDto, Opportunity>()
            .ForMember(dest => dest.Id,
                opt => opt.Ignore())
            .ForMember(dest => dest.Stage,
                opt => opt.MapFrom(_ => OpportunityStage.Open))
            .ForMember(dest => dest.ServiceInterests,
                opt => opt.Ignore())
            .ForMember(dest => dest.Lead,
                opt => opt.Ignore())
            .ForMember(dest => dest.Client,
                opt => opt.Ignore())
            .ForMember(dest => dest.Owner,
                opt => opt.Ignore())
            .ForMember(dest => dest.ClientId,
                opt => opt.Ignore())
            .ForMember(dest => dest.OwnerId,
                opt => opt.Ignore());
        
        CreateMap<UpdateOpportunityDto, Opportunity>()
            .ForMember(dest => dest.Id,
                opt => opt.Ignore())
            .ForMember(dest => dest.Stage,
                opt => opt.Ignore())
            .ForMember(dest => dest.LeadId,
                opt => opt.Ignore())
            .ForMember(dest => dest.Lead,
                opt => opt.Ignore())
            .ForMember(dest => dest.ClientId,
                opt => opt.Ignore())
            .ForMember(dest => dest.Client,
                opt => opt.Ignore())
            .ForMember(dest => dest.OwnerId,
                opt => opt.Ignore())
            .ForMember(dest => dest.Owner,
                opt => opt.Ignore())
            .ForMember(dest => dest.ServiceInterests,
                opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt,
                opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy,
                opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt,
                opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedBy,
                opt => opt.Ignore())
            .ForMember(dest => dest.RowVersion,
                opt => opt.Ignore());
    }
}