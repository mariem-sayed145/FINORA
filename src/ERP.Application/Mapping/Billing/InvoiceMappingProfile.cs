using AutoMapper;
using ERP.Application.DTOs.Billing;
using ERP.Domain.Entities.Billing;

namespace ERP.Application.Mapping.Billing;

/// <summary>
/// AutoMapper profile for the invoice read models.
/// </summary>
/// <remarks>
/// Monetary totals are never mapped straight from request DTOs: they are
/// computed by <c>InvoiceServices</c> before the entity is persisted
/// (SRS-INV-003).
/// </remarks>
public sealed class InvoiceMappingProfile : Profile
{
    public InvoiceMappingProfile()
    {
        CreateMap<InvoiceLine, InvoiceLineDto>()
            .ForMember(dest => dest.LineAmount,
                opt => opt.MapFrom(src => src.LineTotal))
            .ForMember(dest => dest.ServiceId,
                opt => opt.MapFrom(src => src.ContractServiceId));

        CreateMap<Invoice, InvoiceDto>()
            .ForMember(dest => dest.Total,
                opt => opt.MapFrom(src => src.TotalAmount))
            .ForMember(dest => dest.Status,
                opt => opt.MapFrom(src => src.Status.ToString()))
            .ForMember(dest => dest.IssueDate,
                opt => opt.MapFrom(src =>
                    src.Status == Domain.Enums.InvoiceStatus.Draft
                        ? (DateOnly?)null
                        : src.IssueDate))
            .ForMember(dest => dest.TotalPaid,
                opt => opt.MapFrom(src => SumValidPayments(src)))
            .ForMember(dest => dest.RemainingBalance,
                opt => opt.MapFrom(src =>
                    src.TotalAmount - SumValidPayments(src)))
            .ForMember(dest => dest.Version,
                opt => opt.MapFrom(src => Convert.ToBase64String(src.RowVersion)));

        CreateMap<CreditNote, CreditNoteDto>();

        CreateMap<CreateInvoiceLineDto, InvoiceLine>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.InvoiceId, opt => opt.Ignore())
            .ForMember(dest => dest.Invoice, opt => opt.Ignore())
            .ForMember(dest => dest.TaxAmount, opt => opt.Ignore())
            .ForMember(dest => dest.DiscountAmount, opt => opt.Ignore())
            .ForMember(dest => dest.LineTotal, opt => opt.Ignore())
            .ForMember(dest => dest.ContractServiceId,
                opt => opt.MapFrom(src => src.ServiceId))
            .ForMember(dest => dest.ContractService, opt => opt.Ignore())
            .ForMember(dest => dest.SourceType, opt => opt.Ignore())
            .ForMember(dest => dest.SourceId, opt => opt.Ignore());
    }

    /// <summary>
    /// Sums payments that still count towards the balance. Reversed payments and
    /// their compensating reversal rows are excluded, so a reversal restores the
    /// remaining balance (BRU-03).
    /// </summary>
    private static decimal SumValidPayments(Invoice invoice) =>
        invoice.Payments
            .Where(p => p.Status != Domain.Enums.PaymentStatus.Reversed &&
                        p.ReversalOfPaymentId == null)
            .Sum(p => p.Amount);
}