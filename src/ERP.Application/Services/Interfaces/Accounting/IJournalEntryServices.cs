using ERP.Application.Common.Idempotency;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Accounting;

namespace ERP.Application.Services.Interfaces.Accounting;

public interface IJournalEntryServices
{
    /// <summary>E152</summary>
    Task<GenericResult<PaginatedList<JournalEntrySummaryDto>>> GetAllAsync(
        GetJournalEntriesQueryDto query,
        CancellationToken cancellationToken = default);

    /// <summary>E154</summary>
    Task<GenericResult<JournalEntryDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>E153 - creates a Draft entry.</summary>
    Task<GenericResult<JournalEntryDto>> CreateAsync(
        CreateJournalEntryDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>E155 - changes the header of a Draft entry, and optionally replaces its lines.</summary>
    Task<GenericResult<JournalEntryDto>> UpdateAsync(
        Guid id,
        UpdateJournalEntryDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>E156 - deletes a Draft entry.</summary>
    Task<Result> DeleteAsync(Guid id, string? version, CancellationToken cancellationToken = default);

    /// <summary>E157 - checks the entry without posting it.</summary>
    Task<GenericResult<JournalEntryValidationDto>> ValidateAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>E158 - posts a Draft entry. Runs once per Idempotency-Key.</summary>
    Task<IdempotentResult<JournalEntryDto>> PostAsync(
        Guid id,
        string? idempotencyKey,
        PostJournalEntryDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>E159 - reverses a Posted entry with a mirrored entry. Runs once per Idempotency-Key.</summary>
    Task<IdempotentResult<JournalEntryDto>> ReverseAsync(
        Guid id,
        string? idempotencyKey,
        ReverseJournalEntryDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>E164</summary>
    Task<GenericResult<SourceReferenceDto>> GetSourceAsync(Guid id, CancellationToken cancellationToken = default);
}
