using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Idempotency;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Accounting;
using ERP.Application.Services.Interfaces.Accounting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.Accounting;

/// <summary>Journal entries and their lines, E152 to E164 (spec section 22.2).</summary>
[ApiController]
[Route("api/v1/journal-entries")]
[Authorize]
public sealed class JournalEntriesController : ControllerBase
{
    private const string IdempotencyKeyHeader = "Idempotency-Key";
    private const string ReplayedHeader = "Idempotent-Replayed";

    private readonly IJournalEntryServices _entries;
    private readonly IJournalEntryLineServices _lines;

    public JournalEntriesController(IJournalEntryServices entries, IJournalEntryLineServices lines)
    {
        _entries = entries;
        _lines = lines;
    }

    /// <summary>E152 - list journal entries, with filters, search, sorting and paging.</summary>
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Accounting.JournalEntriesRead)]
    public async Task<ActionResult<PaginatedList<JournalEntrySummaryDto>>> GetAll(
        [FromQuery] GetJournalEntriesQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _entries.GetAllAsync(query, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : ErrorResult(result);
    }

    /// <summary>E153 - create a Draft entry. The server sets the status, the number and the source.</summary>
    [HttpPost]
    [Authorize(Policy = PermissionConstants.Accounting.JournalEntriesCreate)]
    public async Task<ActionResult<JournalEntryDto>> Create(
        [FromBody] CreateJournalEntryDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _entries.CreateAsync(dto, cancellationToken);

        return result.IsSuccess && result.Data is not null
            ? Created($"/api/v1/journal-entries/{result.Data.Id}", result.Data)
            : ErrorResult(result);
    }

    /// <summary>E154 - get one entry with its lines.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Accounting.JournalEntriesRead)]
    public async Task<ActionResult<JournalEntryDto>> GetById(Guid id, CancellationToken cancellationToken) =>
        ToActionResult(await _entries.GetByIdAsync(id, cancellationToken));

    /// <summary>E155 - change the header of a Draft entry, and optionally replace its lines.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Accounting.JournalEntriesUpdate)]
    public async Task<ActionResult<JournalEntryDto>> Update(
        Guid id,
        [FromBody] UpdateJournalEntryDto dto,
        CancellationToken cancellationToken) =>
        ToActionResult(await _entries.UpdateAsync(id, dto, cancellationToken));

    /// <summary>E156 - delete a Draft entry. Send the entry's current version as the "version" query value.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Accounting.JournalEntriesDelete)]
    public async Task<ActionResult> Delete(
        Guid id,
        [FromQuery] string? version,
        CancellationToken cancellationToken)
    {
        var result = await _entries.DeleteAsync(id, version, cancellationToken);
        return result.IsSuccess ? NoContent() : ErrorResult(result);
    }

    /// <summary>E157 - check an entry without posting it. Changes nothing.</summary>
    [HttpPost("{id:guid}/validate")]
    [Authorize(Policy = PermissionConstants.Accounting.JournalEntriesRead)]
    public async Task<ActionResult<JournalEntryValidationDto>> Validate(Guid id, CancellationToken cancellationToken)
    {
        var result = await _entries.ValidateAsync(id, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : ErrorResult(result);
    }

    /// <summary>
    /// E158 - post a Draft entry. Needs the Idempotency-Key header (8 to 128 characters). Sending the same key and
    /// body again returns the first result with the header Idempotent-Replayed: true.
    /// </summary>
    [HttpPost("{id:guid}/post")]
    [Authorize(Policy = PermissionConstants.Accounting.JournalEntriesPost)]
    public async Task<ActionResult<JournalEntryDto>> Post(
        Guid id,
        [FromHeader(Name = IdempotencyKeyHeader)] string? idempotencyKey,
        [FromBody] PostJournalEntryDto dto,
        CancellationToken cancellationToken) =>
        ToIdempotentActionResult(await _entries.PostAsync(id, idempotencyKey, dto, cancellationToken));

    /// <summary>
    /// E159 - reverse a Posted entry. Creates a new Posted entry with debit and credit swapped and marks the
    /// original Reversed. Needs the Idempotency-Key header.
    /// </summary>
    [HttpPost("{id:guid}/reverse")]
    [Authorize(Policy = PermissionConstants.Accounting.JournalEntriesReverse)]
    public async Task<ActionResult<JournalEntryDto>> Reverse(
        Guid id,
        [FromHeader(Name = IdempotencyKeyHeader)] string? idempotencyKey,
        [FromBody] ReverseJournalEntryDto dto,
        CancellationToken cancellationToken) =>
        ToIdempotentActionResult(await _entries.ReverseAsync(id, idempotencyKey, dto, cancellationToken));

    /// <summary>E160 - the lines of an entry.</summary>
    [HttpGet("{id:guid}/lines")]
    [Authorize(Policy = PermissionConstants.Accounting.JournalEntriesRead)]
    public async Task<ActionResult<IReadOnlyList<JournalLineDto>>> GetLines(Guid id, CancellationToken cancellationToken)
    {
        var result = await _lines.GetLinesAsync(id, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : ErrorResult(result);
    }

    /// <summary>E161 - add a line to a Draft entry. Returns the entry.</summary>
    [HttpPost("{id:guid}/lines")]
    [Authorize(Policy = PermissionConstants.Accounting.JournalEntriesUpdate)]
    public async Task<ActionResult<JournalEntryDto>> AddLine(
        Guid id,
        [FromBody] SaveJournalLineDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _lines.AddLineAsync(id, dto, cancellationToken);

        return result.IsSuccess && result.Data is not null
            ? Created($"/api/v1/journal-entries/{id}/lines", result.Data)
            : ErrorResult(result);
    }

    /// <summary>E162 - change a line of a Draft entry. Returns the entry.</summary>
    [HttpPut("{id:guid}/lines/{lineId:guid}")]
    [Authorize(Policy = PermissionConstants.Accounting.JournalEntriesUpdate)]
    public async Task<ActionResult<JournalEntryDto>> UpdateLine(
        Guid id,
        Guid lineId,
        [FromBody] SaveJournalLineDto dto,
        CancellationToken cancellationToken) =>
        ToActionResult(await _lines.UpdateLineAsync(id, lineId, dto, cancellationToken));

    /// <summary>E163 - remove a line of a Draft entry. Send the entry's current version as the "version" query value.</summary>
    [HttpDelete("{id:guid}/lines/{lineId:guid}")]
    [Authorize(Policy = PermissionConstants.Accounting.JournalEntriesUpdate)]
    public async Task<ActionResult<JournalEntryDto>> RemoveLine(
        Guid id,
        Guid lineId,
        [FromQuery] string? version,
        CancellationToken cancellationToken) =>
        ToActionResult(await _lines.RemoveLineAsync(id, lineId, version, cancellationToken));

    /// <summary>E164 - the business transaction the entry was generated from.</summary>
    [HttpGet("{id:guid}/source")]
    [Authorize(Policy = PermissionConstants.Accounting.JournalEntriesRead)]
    public async Task<ActionResult<SourceReferenceDto>> GetSource(Guid id, CancellationToken cancellationToken)
    {
        var result = await _entries.GetSourceAsync(id, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : ErrorResult(result);
    }

    private ActionResult<JournalEntryDto> ToActionResult(GenericResult<JournalEntryDto> result) =>
        result.IsSuccess && result.Data is not null ? Ok(result.Data) : ErrorResult(result);

    private ActionResult<JournalEntryDto> ToIdempotentActionResult(IdempotentResult<JournalEntryDto> outcome)
    {
        if (!outcome.Result.IsSuccess || outcome.Result.Data is null)
            return ErrorResult(outcome.Result);

        if (outcome.Replayed)
            Response.Headers[ReplayedHeader] = "true";

        return StatusCode(outcome.StatusCode, outcome.Result.Data);
    }

    private ActionResult ErrorResult(Result result) =>
        JournalEntryErrors.CodeOf(result.Error) switch
        {
            IdempotencyErrors.AuthenticatedUserRequired => Unauthorized(result),
            IdempotencyErrors.KeyRequired or
            IdempotencyErrors.KeyInvalid or
            JournalEntryErrors.ReasonRequired => BadRequest(result),

            IdempotencyErrors.KeyReused or
            IdempotencyErrors.InProgress => Conflict(result),

            JournalEntryErrors.NotEnoughLines or
            JournalEntryErrors.Unbalanced or
            JournalEntryErrors.AlreadyPosted or
            JournalEntryErrors.NotPosted or
            JournalEntryErrors.AlreadyReversed or
            JournalEntryErrors.CannotReverseReversal => UnprocessableEntity(result),

            JournalEntryErrors.NotFound or
            JournalEntryErrors.LineNotFound or
            JournalEntryErrors.AccountNotFound => NotFound(result),

            JournalEntryErrors.NotDraft or
            JournalEntryErrors.SystemGenerated or
            JournalEntryErrors.VersionConflict => Conflict(result),

            JournalEntryErrors.InvalidLine or
            JournalEntryErrors.AccountInactive => UnprocessableEntity(result),

            _ => BadRequest(result)
        };
}
