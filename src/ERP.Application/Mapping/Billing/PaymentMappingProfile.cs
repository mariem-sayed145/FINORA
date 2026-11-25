using AutoMapper;
using ERP.Application.DTOs.Billing;
using ERP.Domain.Entities.Billing;

namespace ERP.Application.Mapping.Billing;

/// <summary>
/// AutoMapper profile for the payment read model.
/// </summary>
public sealed class PaymentMappingProfile : Profile
{
    public PaymentMappingProfile()
    {
        CreateMap<Payment, PaymentDto>()
            .ForMember(dest => dest.Reference,
                opt => opt.MapFrom(src => src.ExternalReference))
            .ForMember(dest => dest.Status,
                opt => opt.MapFrom(src => src.Status.ToString()))
            .ForMember(dest => dest.RecordedAt,
                opt => opt.MapFrom(src => src.CreatedAt))
            .ForMember(dest => dest.Version,
                opt => opt.MapFrom(src => Convert.ToBase64String(src.RowVersion)));
    }
}
