using System.Linq.Expressions;
using AutoMapper;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Exceptions;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Billing;
using ERP.Application.Repositories.Billing;
using ERP.Application.Services.Interfaces.Billing;
using ERP.Domain.Entities.Billing;
using ERP.Domain.Enums;

namespace ERP.Application.Services.Implementations.Billing;

/// <summary>
/// Default implementation of <see cref="IPaymentServices"/>.
/// </summary>
/// <remarks>
/// Payment recording is atomic with the invoice status change (SRS-PAY-004).
/// Overpayments are rejected per BRP-06 and DR-11, and reversals create a
/// compensating record rather than deleting anything (SRS-PAY-003).
/// <para>
/// Journal entries for payments are not created yet: the account mapping policy
/// is still open (OQ-11 / DR-04). The TODO below marks where it will go.
/// </para>
/// </remarks>
public sealed class PaymentServices : IPaymentServices
{
    private readonly IPaymentRepository _repository;
    private readonly IInvoiceRepository _invoices;
    private readonly IMapper _mapper;

    public PaymentServices(
        IPaymentRepository repository,
        IInvoiceRepository invoices,
        IMapper mapper)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _invoices = invoices ?? throw new ArgumentNullException(nameof(invoices));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    /// <inheritdoc />
    public async Task<GenericResult<PaymentResultDto>> RecordAsync(
        Guid invoiceId,
        CreatePaymentDto dto,
        CancellationToken cancellationToken = default)
    {
        if (dto.Amount <= 0)
            return Failure(PaymentErrors.InvalidAmount);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (dto.PaymentDate > today)
            return Failure(PaymentErrors.FutureDate);

        var invoice = await _invoices.GetWithDetailsForUpdateAsync(
            invoiceId, cancellationToken);

        if (invoice is null)
            return Failure(PaymentErrors.InvoiceNotFound);

        if (!IsPayable(invoice.Status))
            return Failure(PaymentErrors.InvoiceNotPayable);

        var paid = SumValidPayments(invoice);
        var remaining = invoice.TotalAmount - paid;

        // BRP-06 (Proposed) as recommended by DR-11: reject overpayments.
        if (dto.Amount > remaining)
            return Failure(PaymentErrors.ExceedsRemainingBalance);

        var payment = new Payment
        {
            PaymentReference = CreatePaymentReference(),
            InvoiceId = invoice.Id,
            Amount = dto.Amount,
            PaymentDate = dto.PaymentDate.ToDateTime(TimeOnly.MinValue),
            Method = dto.Method.Trim(),
            ExternalReference = NormalizeOptionalText(dto.Reference),
            CurrencyCode = NormalizeOptionalText(dto.CurrencyCode),
            Notes = NormalizeOptionalText(dto.Notes),
            Status = PaymentStatus.Completed,
            CreatedAt = DateTime.UtcNow
        };

        invoice.Payments.Add(payment);

        // TODO(DR-04 / OQ-11): build and post the cash/receivable journal entry
        // inside this same transaction once the accounting policy is confirmed.

        DeriveStatus(invoice, paid + payment.Amount, today);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericResult<PaymentResultDto>.Failure(PaymentErrors.VersionConflict);
        }

        return BuildResult(payment, invoice);
    }

    /// <inheritdoc />
    public async Task<GenericResult<PaginatedList<PaymentDto>>> GetForInvoiceAsync(
        Guid invoiceId,
        GetPaymentsQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var invoice = await _invoices.GetByIdAsync(invoiceId, cancellationToken);

        if (invoice is null)
            return GenericResult<PaginatedList<PaymentDto>>.Failure(
                PaymentErrors.InvoiceNotFound);

        var page = await _repository.GetAllAsync(
            query.PageNumber,
            query.PageSize,
            BuildPredicate(query, invoiceId),
            items => ApplySorting(items, query.SortBy, query.Descending),
            cancellationToken);

        return GenericResult<PaginatedList<PaymentDto>>.Success(new PaginatedList<PaymentDto>(
            _mapper.Map<IReadOnlyList<PaymentDto>>(page.Items),
            page.TotalCount,
            page.PageNumber,
            page.PageSize));
    }

    /// <inheritdoc />
    public async Task<PaginatedList<PaymentDto>> GetAllAsync(
        GetPaymentsQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var page = await _repository.GetAllAsync(
            query.PageNumber,
            query.PageSize,
            BuildPredicate(query, null),
            items => ApplySorting(items, query.SortBy, query.Descending),
            cancellationToken);

        return new PaginatedList<PaymentDto>(
            _mapper.Map<IReadOnlyList<PaymentDto>>(page.Items),
            page.TotalCount,
            page.PageNumber,
            page.PageSize);
    }

    /// <inheritdoc />
    public async Task<GenericResult<PaymentDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var payment = await _repository.GetByIdAsync(id, cancellationToken);

        return payment is null
            ? GenericResult<PaymentDto>.Failure(PaymentErrors.NotFound)
            : GenericResult<PaymentDto>.Success(_mapper.Map<PaymentDto>(payment));
    }

    /// <inheritdoc />
    public async Task<GenericResult<PaymentResultDto>> ReverseAsync(
        Guid paymentId,
        ReversePaymentDto dto,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Reason))
            return GenericResult<PaymentResultDto>.Failure(PaymentErrors.ReasonRequired);

        var original = await _repository.GetWithInvoiceForUpdateAsync(
            paymentId, cancellationToken);

        if (original is null)
            return GenericResult<PaymentResultDto>.Failure(PaymentErrors.NotFound);

        if (!TryDecodeVersion(dto.Version, out var requestedVersion))
            return GenericResult<PaymentResultDto>.Failure(PaymentErrors.InvalidVersion);

        if (!original.RowVersion.SequenceEqual(requestedVersion))
            return GenericResult<PaymentResultDto>.Failure(PaymentErrors.VersionConflict);

        if (original.Status == PaymentStatus.Reversed)
            return GenericResult<PaymentResultDto>.Failure(PaymentErrors.AlreadyReversed);

        var invoice = original.Invoice;
        var reversalDate = dto.ReversalDate ?? DateOnly.FromDateTime(DateTime.UtcNow);

        // Compensating record: the original row is kept and marked Reversed
        // (SRS-PAY-003); nothing is deleted. The reversal row records what was
        // undone and is excluded from balance sums.
        var reversal = new Payment
        {
            PaymentReference = CreatePaymentReference(),
            InvoiceId = invoice.Id,
            Amount = original.Amount,
            PaymentDate = reversalDate.ToDateTime(TimeOnly.MinValue),
            Method = original.Method,
            ExternalReference = original.ExternalReference,
            CurrencyCode = original.CurrencyCode,
            Notes = $"Reversal: {dto.Reason.Trim()}",
            Status = PaymentStatus.Completed,
            ReversalOfPaymentId = original.Id,
            CreatedAt = DateTime.UtcNow
        };

        original.Status = PaymentStatus.Reversed;

        invoice.Payments.Add(reversal);

        // TODO(DR-04 / OQ-11): post the reversing journal entry here.

        var paidAfterReversal = SumValidPayments(invoice);
        DeriveStatus(
            invoice,
            paidAfterReversal,
            DateOnly.FromDateTime(DateTime.UtcNow));

        _repository.SetOriginalRowVersion(original, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericResult<PaymentResultDto>.Failure(PaymentErrors.VersionConflict);
        }

        return BuildResult(reversal, invoice);
    }

    // ---------------------------------------------------------------- helpers

    /// <summary>
    /// Only issued, partially paid or overdue invoices accept payments; drafts,
    /// cancelled and fully paid ones do not (SRS-PAY-008).
    /// </summary>
    private static bool IsPayable(InvoiceStatus status) =>
        status is InvoiceStatus.Issued
            or InvoiceStatus.PartiallyPaid
            or InvoiceStatus.Overdue;

    /// <summary>
    /// Sum of the amounts that still count towards the invoice balance.
    /// </summary>
    /// <remarks>
    /// Two kinds of rows never contribute: payments already flagged
    /// <c>Reversed</c>, and the compensating reversal rows themselves (they carry
    /// <see cref="Payment.ReversalOfPaymentId"/>). Both stay in the table so the
    /// history remains auditable (SRS-PAY-003).
    /// </remarks>
    private static decimal SumValidPayments(Invoice invoice) =>
        invoice.Payments
            .Where(payment => payment.Status != PaymentStatus.Reversed &&
                              payment.ReversalOfPaymentId == null)
            .Sum(payment => payment.Amount);

    /// <summary>
    /// Re-derives the invoice status from the amount paid and the due date
    /// (SRS-INV-006: PartiallyPaid, Paid and Overdue are never client-set).
    /// </summary>
    private static void DeriveStatus(
        Invoice invoice,
        decimal totalPaid,
        DateOnly today)
    {
        if (invoice.Status == InvoiceStatus.Draft ||
            invoice.Status == InvoiceStatus.Cancelled)
            return;

        if (totalPaid >= invoice.TotalAmount && invoice.TotalAmount > 0)
        {
            invoice.Status = InvoiceStatus.Paid;
            return;
        }

        invoice.Status = invoice.DueDate < today && totalPaid < invoice.TotalAmount
            ? InvoiceStatus.Overdue
            : totalPaid > 0
                ? InvoiceStatus.PartiallyPaid
                : InvoiceStatus.Issued;
    }

    private GenericResult<PaymentResultDto> BuildResult(Payment payment, Invoice invoice)
    {
        var paid = SumValidPayments(invoice);

        return GenericResult<PaymentResultDto>.Success(new PaymentResultDto
        {
            Payment = _mapper.Map<PaymentDto>(payment),
            Invoice = new InvoiceSummaryAfterPaymentDto
            {
                Total = invoice.TotalAmount,
                TotalPaid = paid,
                RemainingBalance = invoice.TotalAmount - paid,
                Status = invoice.Status.ToString(),
                Version = Convert.ToBase64String(invoice.RowVersion)
            }
        });
    }

    private static bool TryDecodeVersion(string? version, out byte[] rowVersion)
    {
        rowVersion = [];
        if (string.IsNullOrWhiteSpace(version))
            return false;

        try
        {
            rowVersion = Convert.FromBase64String(version);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static GenericResult<PaymentResultDto> Failure(string error) =>
        GenericResult<PaymentResultDto>.Failure(error);

    private static Expression<Func<Payment, bool>> BuildPredicate(
        GetPaymentsQueryDto query,
        Guid? forcedInvoiceId)
    {
        var invoiceId = forcedInvoiceId ?? query.InvoiceId;

        var status = string.IsNullOrWhiteSpace(query.Status)
            ? null
            : query.Status.Trim();

        var method = string.IsNullOrWhiteSpace(query.Method)
            ? null
            : query.Method.Trim();

        var search = string.IsNullOrWhiteSpace(query.Search)
            ? null
            : query.Search.Trim();

        var from = query.From.HasValue
            ? query.From.Value.ToDateTime(TimeOnly.MinValue)
            : (DateTime?)null;

        var to = query.To.HasValue
            ? query.To.Value.ToDateTime(TimeOnly.MaxValue)
            : (DateTime?)null;

        return payment =>
            (!invoiceId.HasValue || payment.InvoiceId == invoiceId.Value) &&
            (status == null || payment.Status.ToString() == status) &&
            (method == null || payment.Method == method) &&
            (!from.HasValue || payment.PaymentDate >= from.Value) &&
            (!to.HasValue || payment.PaymentDate <= to.Value) &&
            (!query.MinAmount.HasValue || payment.Amount >= query.MinAmount.Value) &&
            (!query.MaxAmount.HasValue || payment.Amount <= query.MaxAmount.Value) &&
            (search == null ||
             (payment.ExternalReference != null &&
              payment.ExternalReference.Contains(search)));
    }

    private static IOrderedQueryable<Payment> ApplySorting(
        IQueryable<Payment> payments,
        string? sortBy,
        bool descending)
    {
        // Secondary key on Id keeps paging deterministic when values collide.
        return (sortBy?.Trim().ToLowerInvariant(), descending) switch
        {
            ("amount", false) =>
                payments.OrderBy(p => p.Amount).ThenBy(p => p.Id),
            ("amount", true) =>
                payments.OrderByDescending(p => p.Amount).ThenByDescending(p => p.Id),

            ("recordedat", false) =>
                payments.OrderBy(p => p.CreatedAt).ThenBy(p => p.Id),
            ("recordedat", true) =>
                payments.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id),

            ("paymentdate", false) =>
                payments.OrderBy(p => p.PaymentDate).ThenBy(p => p.Id),

            _ =>
                payments.OrderByDescending(p => p.PaymentDate).ThenByDescending(p => p.Id)
        };
    }

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string CreatePaymentReference() =>
        $"PAY-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}";
}
