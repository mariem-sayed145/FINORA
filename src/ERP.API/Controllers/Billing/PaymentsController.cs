using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Billing;
using ERP.Application.Services.Interfaces.Billing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.Billing;

/// <summary>
/// Records, lists and reverses payments against invoices
/// (SRS-FR-042..045, SRS-PAY-001..009).
/// </summary>
/// <remarks>
/// Implements API endpoints E130–E134. Recording a payment is atomic with the
/// invoice status recalculation, and reversals create a compensating record
/// instead of deleting the original (SRS-PAY-003/004).
/// <para>
/// Financial commands require an <c>Idempotency-Key</c> header; a missing key is
/// rejected with 400. The key is validated but not persisted yet because the
/// idempotency store is deferred (CG-25).
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class PaymentsController : ControllerBase
{
    private const string IdempotencyHeaderName = "Idempotency-Key";
    private const int MinIdempotencyKeyLength = 8;
    private const int MaxIdempotencyKeyLength = 128;

    private static readonly string[] AllowedSortValues =
        ["paymentDate", "recordedAt", "amount"];

    private static readonly string[] AllowedStatuses =
        Enum.GetNames<ERP.Domain.Enums.PaymentStatus>();

    private readonly IPaymentServices _services;

    public PaymentsController(IPaymentServices services)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
    }

    /// <summary>Records a payment against an invoice (E130).</summary>
    /// <param name="invoiceId">The invoice being paid.</param>
    /// <param name="dto">Amount, date, method and optional reference.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost("invoices/{invoiceId:guid}/payments")]
    [Authorize(Policy = PermissionConstants.Billing.PaymentsRecord)]
    public async Task<ActionResult<PaymentResultDto>> Record(
        Guid invoiceId,
        [FromBody] CreatePaymentDto dto,
        [FromHeader(Name = IdempotencyHeaderName)] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var idempotencyError = ValidateIdempotencyKey(idempotencyKey);

        if (idempotencyError is not null)
            return idempotencyError;

        var result = await _services.RecordAsync(invoiceId, dto, cancellationToken);

        if (!result.IsSuccess || result.Data is null)
            return MapError(result);

        return Created(
            $"/api/v1/payments/{result.Data.Payment.Id}",
            result.Data);
    }

    /// <summary>Lists the payments of one invoice (E131).</summary>
    /// <param name="invoiceId">The invoice whose payments are returned.</param>
    /// <param name="query">Filter, sort and pagination parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("invoices/{invoiceId:guid}/payments")]
    [Authorize(Policy = PermissionConstants.Billing.PaymentsRead)]
    public async Task<ActionResult<PaginatedList<PaymentDto>>> GetForInvoice(
        Guid invoiceId,
        [FromQuery] GetPaymentsQueryDto query,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateListQuery(query);

        if (validationError is not null)
            return validationError;

        var result = await _services.GetForInvoiceAsync(
            invoiceId, query, cancellationToken);

        return result.IsSuccess && result.Data is not null
            ? Ok(result.Data)
            : MapError(result);
    }

    /// <summary>Lists payments across all invoices (E132).</summary>
    /// <param name="query">Filter, sort and pagination parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("payments")]
    [Authorize(Policy = PermissionConstants.Billing.PaymentsRead)]
    public async Task<ActionResult<PaginatedList<PaymentDto>>> GetAll(
        [FromQuery] GetPaymentsQueryDto query,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateListQuery(query);

        if (validationError is not null)
            return validationError;

        var result = await _services.GetAllAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>Returns one payment by identifier (E133).</summary>
    /// <param name="paymentId">Payment identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("payments/{paymentId:guid}")]
    [Authorize(Policy = PermissionConstants.Billing.PaymentsRead)]
    public async Task<ActionResult<PaymentDto>> GetById(
        Guid paymentId,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetByIdAsync(paymentId, cancellationToken);

        return result.IsSuccess && result.Data is not null
            ? Ok(result.Data)
            : MapError(result);
    }

    /// <summary>Reverses a recorded payment (E134).</summary>
    /// <param name="paymentId">The payment being reversed.</param>
    /// <param name="dto">Reason, optional reversal date and the concurrency token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost("payments/{paymentId:guid}/reverse")]
    [Authorize(Policy = PermissionConstants.Billing.PaymentsReverse)]
    public async Task<ActionResult<PaymentResultDto>> Reverse(
        Guid paymentId,
        [FromBody] ReversePaymentDto dto,
        [FromHeader(Name = IdempotencyHeaderName)] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var idempotencyError = ValidateIdempotencyKey(idempotencyKey);

        if (idempotencyError is not null)
            return idempotencyError;

        var result = await _services.ReverseAsync(paymentId, dto, cancellationToken);

        return result.IsSuccess && result.Data is not null
            ? Ok(result.Data)
            : MapError(result);
    }

    // ---------------------------------------------------------------- helpers

    private ActionResult<T> MapError<T>(GenericResult<T> result) =>
        result.Error switch
        {
            PaymentErrors.NotFound or
            PaymentErrors.InvoiceNotFound => NotFound(result),

            PaymentErrors.VersionConflict or
            PaymentErrors.AlreadyReversed => Conflict(result),

            PaymentErrors.InvalidAmount or
            PaymentErrors.ExceedsRemainingBalance or
            PaymentErrors.InvoiceNotPayable or
            PaymentErrors.FutureDate or
            PaymentErrors.ReasonRequired => UnprocessableEntity(result),

            _ => BadRequest(result)
        };

    /// <summary>
    /// Validates the required financial idempotency key header.
    /// Returns a 400 result when it is missing or malformed.
    /// </summary>
    private BadRequestObjectResult? ValidateIdempotencyKey(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return new BadRequestObjectResult(
                $"The {IdempotencyHeaderName} header is required for this operation.");
        }

        var key = raw.ToString().Trim();

        if (key.Length is < MinIdempotencyKeyLength or > MaxIdempotencyKeyLength)
        {
            return new BadRequestObjectResult(
                $"The {IdempotencyHeaderName} header must be between " +
                $"{MinIdempotencyKeyLength} and {MaxIdempotencyKeyLength} characters.");
        }

        return null;
    }

    private static BadRequestObjectResult? ValidateListQuery(
        GetPaymentsQueryDto query)
    {
        if (query.PageNumber < 1)
            return new BadRequestObjectResult(
                "PageNumber must be greater than zero.");

        if (query.PageSize is < 1 or > GetPaymentsQueryDto.MaximumPageSize)
        {
            return new BadRequestObjectResult(
                $"PageSize must be between 1 and {GetPaymentsQueryDto.MaximumPageSize}.");
        }

        if (!AllowedSortValues.Contains(
                query.SortBy,
                StringComparer.OrdinalIgnoreCase))
        {
            return new BadRequestObjectResult(
                $"SortBy must be one of: {string.Join(", ", AllowedSortValues)}.");
        }

        if (!string.IsNullOrWhiteSpace(query.Status) &&
            !AllowedStatuses.Contains(
                query.Status,
                StringComparer.OrdinalIgnoreCase))
        {
            return new BadRequestObjectResult(
                $"Status must be one of: {string.Join(", ", AllowedStatuses)}.");
        }

        if (query.From.HasValue && query.To.HasValue && query.From > query.To)
        {
            return new BadRequestObjectResult(
                "From cannot be later than To.");
        }

        if (query.MinAmount.HasValue && query.MaxAmount.HasValue &&
            query.MinAmount > query.MaxAmount)
        {
            return new BadRequestObjectResult(
                "MinAmount cannot be greater than MaxAmount.");
        }

        return null;
    }
}
