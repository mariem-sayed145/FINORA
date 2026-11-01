using AutoMapper;
using ERP.Application.DTOs.CRM;
using ERP.Domain.Entities.CRM;
using ERP.Domain.Enums;

namespace ERP.Application.Mapping.CRM;

public sealed class LeadMappingProfile : Profile
{
    public LeadMappingProfile()
    {
        CreateMap<CreateLeadDto, Lead>()
            .ForMember(dest => dest.Id,
                opt => opt.Ignore())
            .ForMember(dest => dest.Status,
                opt => opt.MapFrom(_ => LeadStatus.New))
            .ForMember(dest => dest.OwnerId,
                opt => opt.Ignore())
            .ForMember(dest => dest.Owner,
                opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt,
                opt => opt.Ignore())
            .ForMember(dest => dest.RowVersion,
                opt => opt.Ignore())
            .ForMember(dest => dest.Opportunities,
                opt => opt.Ignore());

        CreateMap<Lead, LeadDto>()
            .ForMember(dest => dest.Status,
                opt => opt.MapFrom(src =>
                    src.Status == LeadStatus.Unqualified ? "Disqualified" : src.Status.ToString()))
            .ForMember(dest => dest.Version,
                opt => opt.MapFrom(src =>
                    Convert.ToBase64String(src.RowVersion)));
        
        CreateMap<UpdateLeadDto, Lead>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.Ignore())
            .ForMember(dest => dest.OwnerId, opt => opt.Ignore())
            .ForMember(dest => dest.Owner, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.RowVersion, opt => opt.Ignore())
            .ForMember(dest => dest.Opportunities, opt => opt.Ignore());
    }
}