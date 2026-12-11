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
/// Creates and manages client invoices (SRS-FR-037..041, SRS-INV-001..013).
/// </summary>
/// <remarks>
/// Implements API endpoints E116–E125 and E128. Cancellation (E126), credit
/// (E127) and the journal-entry trace (E129) are intentionally not exposed yet:
/// they depend on accounting decisions that are still open (OQ-11 / DR-04 and
/// the credit policy in BRP-07).
/// <para>
/// Financial commands require an <c>Idempotency-Key</c> header; a missing key is
/// rejected with 400. The key is validated but not yet persisted because the
/// idempotency store is deferred (CG-25).
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/invoices")]
[Authorize]
public sealed class InvoicesController : ControllerBase
{
    private const string IdempotencyHeaderName = "Idempotency-Key";
    private const int MinIdempotencyKeyLength = 8;
    private const int MaxIdempotencyKeyLength = 128;

    private static readonly string[] AllowedSortValues =
        ["invoiceNumber", "issueDate", "dueDate", "total", "createdAt"];

    private static readonly string[] AllowedStatuses =
        Enum.GetNames<ERP.Domain.Enums.InvoiceStatus>();

    private readonly IInvoiceServices _services;
    private readonly IInvoiceJournalTraceService _journalTrace;

    public InvoicesController(
        IInvoiceServices services,
        IInvoiceJournalTraceService journalTrace)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
        _journalTrace = journalTrace ??
            throw new ArgumentNullException(nameof(journalTrace));
    }

    /// <summary>Lists invoices with filtering, sorting and pagination (E116).</summary>
    /// <param name="query">Filter, sort and pagination parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Billing.InvoicesRead)]
    public async Task<ActionResult<PaginatedList<InvoiceDto>>> GetAll(
        [FromQuery] GetInvoicesQueryDto query,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateListQuery(query);

        if (validationError is not null)
            return validationError;

        var result = await _services.GetAllAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>Creates a draft invoice and computes its totals (E117).</summary>
    /// <param name="dto">Client, links, due date and the billed lines.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost]
    [Authorize(Policy = PermissionConstants.Billing.InvoicesCreate)]
    public async Task<ActionResult<InvoiceDto>> Create(
        [FromBody] CreateInvoiceDto dto,
        [FromHeader(Name = IdempotencyHeaderName)] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var idempotencyError = ValidateIdempotencyKey(idempotencyKey);

        if (idempotencyError is not null)
            return idempotencyError;

        var result = await _services.CreateAsync(dto, cancellationToken);

        if (!result.IsSuccess || result.Data is null)
            return MapError(result);

        return Created($"/api/v1/invoices/{result.Data.Id}", result.Data);
    }

    /// <summary>Previews invoice totals without persisting anything (E120).</summary>
    /// <param name="dto">Lines plus tax and discount amounts.</param>
    [HttpPost("calculate")]
    [Authorize(Policy = PermissionConstants.Billing.InvoicesCreate)]
    public ActionResult<InvoiceTotalsDto> Calculate(
        [FromBody] CalculateInvoiceTotalsDto dto)
    {
        var result = _services.CalculateTotals(dto);

        return result.IsSuccess && result.Data is not null
            ? Ok(result.Data)
            : MapError(result);
    }

    /// <summary>Returns one invoice including its lines (E118).</summary>
    /// <param name="id">Invoice identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Billing.InvoicesRead)]
    public async Task<ActionResult<InvoiceDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetByIdAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Updates the header of a draft invoice (E119).</summary>
    /// <param name="id">Invoice identifier.</param>
    /// <param name="dto">New header values plus the concurrency token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Billing.InvoicesUpdate)]
    public async Task<ActionResult<InvoiceDto>> Update(
        Guid id,
        [FromBody] UpdateInvoiceDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.UpdateAsync(id, dto, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Lists the lines of an invoice (E121).</summary>
    /// <param name="id">Invoice identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("{id:guid}/lines")]
    [Authorize(Policy = PermissionConstants.Billing.InvoicesRead)]
    public async Task<ActionResult<IReadOnlyList<InvoiceLineDto>>> GetLines(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetLinesAsync(id, cancellationToken);

        return result.IsSuccess && result.Data is not null
            ? Ok(result.Data)
            : MapError(result);
    }

    /// <summary>Adds a line to a draft invoice (E122).</summary>
    /// <param name="id">Invoice identifier.</param>
    /// <param name="dto">The new line.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost("{id:guid}/lines")]
    [Authorize(Policy = PermissionConstants.Billing.InvoicesUpdate)]
    public async Task<ActionResult<InvoiceDto>> AddLine(
        Guid id,
        [FromBody] CreateInvoiceLineDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.AddLineAsync(id, dto, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Updates one line of a draft invoice (E123).</summary>
    /// <param name="id">Invoice identifier.</param>
    /// <param name="lineId">Line identifier.</param>
    /// <param name="dto">New line values plus the invoice concurrency token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPut("{id:guid}/lines/{lineId:guid}")]
    [Authorize(Policy = PermissionConstants.Billing.InvoicesUpdate)]
    public async Task<ActionResult<InvoiceDto>> UpdateLine(
        Guid id,
        Guid lineId,
        [FromBody] UpdateInvoiceLineDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.UpdateLineAsync(
            id, lineId, dto, cancellationToken);

        return ToActionResult(result);
    }

    /// <summary>Removes a line from a draft invoice (E124).</summary>
    /// <param name="id">Invoice identifier.</param>
    /// <param name="lineId">Line identifier.</param>
    /// <param name="version">Invoice concurrency token from the last read.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpDelete("{id:guid}/lines/{lineId:guid}")]
    [Authorize(Policy = PermissionConstants.Billing.InvoicesUpdate)]
    public async Task<ActionResult<InvoiceDto>> RemoveLine(
        Guid id,
        Guid lineId,
        [FromQuery] string version,
        CancellationToken cancellationToken)
    {
        var result = await _services.RemoveLineAsync(
            id, lineId, version, cancellationToken);

        return ToActionResult(result);
    }

    /// <summary>Issues a draft invoice, locking it against further edits (E125).</summary>
    /// <param name="id">Invoice identifier.</param>
    /// <param name="dto">Issue date, due date and the concurrency token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost("{id:guid}/issue")]
    [Authorize(Policy = PermissionConstants.Billing.InvoicesIssue)]
    public async Task<ActionResult<InvoiceDto>> Issue(
        Guid id,
        [FromBody] IssueInvoiceDto dto,
        [FromHeader(Name = IdempotencyHeaderName)] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var idempotencyError = ValidateIdempotencyKey(idempotencyKey);

        if (idempotencyError is not null)
            return idempotencyError;

        var result = await _services.IssueAsync(id, dto, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Returns status and remaining balance of an invoice (E128).</summary>
    /// <param name="id">Invoice identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("{id:guid}/balance")]
    [Authorize(Policy = PermissionConstants.Billing.InvoicesRead)]
    public async Task<ActionResult<InvoiceBalanceDto>> GetBalance(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetBalanceAsync(id, cancellationToken);

        return result.IsSuccess && result.Data is not null
            ? Ok(result.Data)
            : MapError(result);
    }

    /// <summary>Cancels an issued invoice that has no recorded payments (E126).</summary>
    /// <param name="id">Invoice identifier.</param>
    /// <param name="dto">Mandatory reason plus the concurrency token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = PermissionConstants.Billing.InvoicesCancel)]
    public async Task<ActionResult<InvoiceDto>> Cancel(
        Guid id,
        [FromBody] CancelInvoiceDto dto,
        [FromHeader(Name = IdempotencyHeaderName)] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var idempotencyError = ValidateIdempotencyKey(idempotencyKey);

        if (idempotencyError is not null)
            return idempotencyError;

        var result = await _services.CancelAsync(id, dto, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Issues a credit against an issued invoice as a separate record (E127).</summary>
    /// <param name="id">Invoice identifier.</param>
    /// <param name="dto">Reason, amount and the concurrency token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost("{id:guid}/credit")]
    [Authorize(Policy = PermissionConstants.Billing.InvoicesCredit)]
    public async Task<ActionResult<CreditNoteDto>> Credit(
        Guid id,
        [FromBody] CreditInvoiceDto dto,
        [FromHeader(Name = IdempotencyHeaderName)] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var idempotencyError = ValidateIdempotencyKey(idempotencyKey);

        if (idempotencyError is not null)
            return idempotencyError;

        var credit = await _services.CreditAsync(id, dto, cancellationToken);

        return credit.IsSuccess && credit.Data is not null
            ? Ok(credit.Data)
            : MapError(credit);
    }

    /// <summary>Returns the journal entries produced by this invoice or its payments (E129).</summary>
    /// <param name="id">Invoice identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("{id:guid}/journal-entries")]
    [Authorize(Policy = PermissionConstants.Accounting.JournalEntriesRead)]
    public async Task<ActionResult<IReadOnlyList<ERP.Application.DTOs.Accounting.JournalEntrySummaryDto>>>
        GetJournalEntries(Guid id, CancellationToken cancellationToken)
    {
        var result = await _journalTrace.GetForInvoiceAsync(id, cancellationToken);

        return result.IsSuccess && result.Data is not null
            ? Ok(result.Data)
            : MapError(result);
    }

    // ---------------------------------------------------------------- helpers

    private ActionResult<T> ToActionResult<T>(GenericResult<T> result) =>
        result.IsSuccess && result.Data is not null
            ? Ok(result.Data)
            : MapError(result);

    private ActionResult<T> MapError<T>(GenericResult<T> result) =>
        result.Error switch
        {
            InvoiceErrors.NotFound or
            InvoiceErrors.LineNotFound or
            InvoiceErrors.ClientNotFound or
            InvoiceErrors.ContractNotFound or
            InvoiceErrors.ContractedServiceNotFound or
            InvoiceErrors.AssignmentNotFound => NotFound(result),

            InvoiceErrors.VersionConflict or
            InvoiceErrors.NotDraft or
            InvoiceErrors.LastLineCannotBeRemoved => Conflict(result),

            InvoiceErrors.ReasonRequired or
            InvoiceErrors.InvalidAmount => UnprocessableEntity(result),

            InvoiceErrors.NoLines or
            InvoiceErrors.InvalidAmount or
            InvoiceErrors.DiscountExceedsSubtotal or
            InvoiceErrors.DueDateBeforeIssueDate => UnprocessableEntity(result),

            _ => BadRequest(result)
        };

    /// <summary>
    /// Validates the optional-but-required-when-present financial idempotency key.
    /// Returns a 400 result when the header is missing or malformed.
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
        GetInvoicesQueryDto query)
    {
        if (query.PageNumber < 1)
            return new BadRequestObjectResult(
                "PageNumber must be greater than zero.");

        if (query.PageSize is < 1 or > GetInvoicesQueryDto.MaximumPageSize)
        {
            return new BadRequestObjectResult(
                $"PageSize must be between 1 and {GetInvoicesQueryDto.MaximumPageSize}.");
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

        if (query.IssueFrom.HasValue && query.IssueTo.HasValue &&
            query.IssueFrom > query.IssueTo)
        {
            return new BadRequestObjectResult(
                "IssueFrom cannot be later than IssueTo.");
        }

        if (query.DueFrom.HasValue && query.DueTo.HasValue &&
            query.DueFrom > query.DueTo)
        {
            return new BadRequestObjectResult(
                "DueFrom cannot be later than DueTo.");
        }

        if (query.MinTotal.HasValue && query.MaxTotal.HasValue &&
            query.MinTotal > query.MaxTotal)
        {
            return new BadRequestObjectResult(
                "MinTotal cannot be greater than MaxTotal.");
        }

        return null;
    }
}
