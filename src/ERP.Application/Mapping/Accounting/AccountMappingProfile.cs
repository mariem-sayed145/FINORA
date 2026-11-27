using AutoMapper;
using ERP.Application.DTOs.Accounting;
using ERP.Domain.Entities.Accounting;

namespace ERP.Application.Mapping.Accounting;

public sealed class AccountMappingProfile : Profile
{
    public AccountMappingProfile()
    {
        CreateMap<Account, AccountDto>()
            .ForMember(dest => dest.Type, opt => opt.MapFrom(src => src.AccountType))
            .ForMember(dest => dest.ParentId, opt => opt.MapFrom(src => src.ParentAccountId))
            .ForMember(dest => dest.Version,
                opt => opt.MapFrom(src => Convert.ToBase64String(src.RowVersion)));
    }
}
