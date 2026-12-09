using AutoMapper;
using ERP.Application.DTOs.Services;
using ERP.Domain.Entities.Services;

namespace ERP.Application.Mapping.Services;

public sealed class ContractMappingProfile : Profile
{
    public ContractMappingProfile()
    {
        CreateMap<Contract, ContractDto>()
            .ForMember(dest => dest.Value,
                opt => opt.MapFrom(src => src.ContractValue))
            .ForMember(dest => dest.Services,
                opt => opt.MapFrom(src => src.ContractServices))
            .ForMember(dest => dest.Version,
                opt => opt.MapFrom(src => Convert.ToBase64String(src.RowVersion)));

        CreateMap<ContractService, ContractedServiceDto>()
            .ForMember(dest => dest.ServiceName,
                opt => opt.MapFrom(src => src.Service.Name))
            .ForMember(dest => dest.Price,
                opt => opt.MapFrom(src => src.AgreedPrice))
            .ForMember(dest => dest.Version,
                opt => opt.MapFrom(src => Convert.ToBase64String(src.RowVersion)));

        CreateMap<CreateContractDto, Contract>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.ContractNumber, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.Ignore())
            .ForMember(dest => dest.ContractValue, opt => opt.MapFrom(src => src.Value))
            .ForMember(dest => dest.Client, opt => opt.Ignore())
            .ForMember(dest => dest.OwnerId, opt => opt.Ignore())
            .ForMember(dest => dest.Owner, opt => opt.Ignore())
            .ForMember(dest => dest.TerminationReason, opt => opt.Ignore())
            .ForMember(dest => dest.ContractServices, opt => opt.Ignore())
            .ForMember(dest => dest.Assignments, opt => opt.Ignore());

        CreateMap<UpdateContractDto, Contract>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.ContractNumber, opt => opt.Ignore())
            .ForMember(dest => dest.ClientId, opt => opt.Ignore())
            .ForMember(dest => dest.Client, opt => opt.Ignore())
            .ForMember(dest => dest.OwnerId, opt => opt.Ignore())
            .ForMember(dest => dest.Owner, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.Ignore())
            .ForMember(dest => dest.TerminationReason, opt => opt.Ignore())
            .ForMember(dest => dest.ContractValue, opt => opt.MapFrom(src => src.Value))
            .ForMember(dest => dest.ContractServices, opt => opt.Ignore())
            .ForMember(dest => dest.Assignments, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.RowVersion, opt => opt.Ignore());
    }
}
