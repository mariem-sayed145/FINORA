using ERP.Application.Common.Results;
using ERP.Application.DTOs.Accounting;

namespace ERP.Application.Services.Interfaces.Accounting;

/// <summary>The lines of a journal entry (E160 to E163).</summary>
public interface IJournalEntryLineServices
{
    /// <summary>E160</summary>
    Task<GenericResult<IReadOnlyList<JournalLineDto>>> GetLinesAsync(
        Guid entryId,
        CancellationToken cancellationToken = default);

    /// <summary>E161 - adds a line to a Draft entry and returns the entry.</summary>
    Task<GenericResult<JournalEntryDto>> AddLineAsync(
        Guid entryId,
        SaveJournalLineDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>E162 - changes a line of a Draft entry and returns the entry.</summary>
    Task<GenericResult<JournalEntryDto>> UpdateLineAsync(
        Guid entryId,
        Guid lineId,
        SaveJournalLineDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>E163 - removes a line of a Draft entry and returns the entry.</summary>
    Task<GenericResult<JournalEntryDto>> RemoveLineAsync(
        Guid entryId,
        Guid lineId,
        string? version,
        CancellationToken cancellationToken = default);
}
