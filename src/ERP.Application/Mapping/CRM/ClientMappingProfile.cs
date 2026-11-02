using AutoMapper;
using System;
using ERP.Application.DTOs.CRM;
using ERP.Domain.Entities.CRM;

namespace ERP.Application.Mapping.CRM;

public sealed class ClientMappingProfile : Profile
{
    public ClientMappingProfile()
    {
        CreateMap<Client, ClientDto>()
            .ForMember(
                dest => dest.Identifier,
                opt => opt.MapFrom(src => src.TaxNumber))
            .ForMember(
                dest => dest.Phone,
                opt => opt.MapFrom(src => src.PhoneNumber))
            .ForMember(
                dest => dest.Version,
                opt => opt.MapFrom(
                    src => Convert.ToBase64String(src.RowVersion)))
            .ForMember(dest => dest.ContractCount, opt => opt.Ignore())
            .ForMember(dest => dest.InvoiceCount, opt => opt.Ignore())
            .ForMember(dest => dest.OpportunityCount, opt => opt.Ignore());

        CreateMap<CreateClientDto, Client>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.TaxNumber,
                opt => opt.MapFrom(src => src.Identifier))
            .ForMember(dest => dest.PhoneNumber,
                opt => opt.MapFrom(src => src.Phone))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(_ => true))
            .ForMember(dest => dest.OwnerId, opt => opt.Ignore())
            .ForMember(dest => dest.Owner, opt => opt.Ignore())
            .ForMember(dest => dest.Opportunities, opt => opt.Ignore())
            .ForMember(dest => dest.Contracts, opt => opt.Ignore());

        CreateMap<UpdateClientDto, Client>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.TaxNumber,
                opt => opt.MapFrom(src => src.Identifier))
            .ForMember(dest => dest.PhoneNumber,
                opt => opt.MapFrom(src => src.Phone))
            .ForMember(dest => dest.IsActive, opt => opt.Ignore())
            .ForMember(dest => dest.OriginOpportunityId, opt => opt.Ignore())
            .ForMember(dest => dest.OwnerId, opt => opt.Ignore())
            .ForMember(dest => dest.Owner, opt => opt.Ignore())
            .ForMember(dest => dest.Opportunities, opt => opt.Ignore())
            .ForMember(dest => dest.Contracts, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.RowVersion, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
            .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
            .ForMember(dest => dest.DeletedBy, opt => opt.Ignore());
    }
}
