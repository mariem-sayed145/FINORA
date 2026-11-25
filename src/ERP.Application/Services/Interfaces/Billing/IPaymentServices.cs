using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Billing;

namespace ERP.Application.Services.Interfaces.Billing;

/// <summary>
/// Use cases for recording, listing and reversing invoice payments
/// (SRS-FR-042..045, SRS-PAY-001..009).
/// </summary>
public interface IPaymentServices
{
    /// <summary>Records a payment against an invoice (E130).</summary>
    Task<GenericResult<PaymentResultDto>> RecordAsync(
        Guid invoiceId,
        CreatePaymentDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Lists the payments of one invoice (E131).</summary>
    Task<GenericResult<PaginatedList<PaymentDto>>> GetForInvoiceAsync(
        Guid invoiceId,
        GetPaymentsQueryDto query,
        CancellationToken cancellationToken = default);

    /// <summary>Lists payments across all invoices (E132).</summary>
    Task<PaginatedList<PaymentDto>> GetAllAsync(
        GetPaymentsQueryDto query,
        CancellationToken cancellationToken = default);

    /// <summary>Returns one payment by identifier (E133).</summary>
    Task<GenericResult<PaymentDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Reverses a recorded payment with a compensating record (E134).</summary>
    Task<GenericResult<PaymentResultDto>> ReverseAsync(
        Guid paymentId,
        ReversePaymentDto dto,
        CancellationToken cancellationToken = default);
}
