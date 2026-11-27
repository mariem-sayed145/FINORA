using ERP.Application.Common;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Exceptions;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Accounting;
using ERP.Application.Repositories.Accounting;
using ERP.Application.Services.Interfaces.Accounting;
using ERP.Domain.Entities.Accounting;

namespace ERP.Application.Services.Implementations.Accounting;

/// <summary>
/// The lines of a draft entry (E160 to E163). The Version a client sends belongs to the entry, not to the line, so
/// two people editing different lines of the same entry cannot overwrite each other silently.
/// </summary>
public class JournalEntryLineServices : IJournalEntryLineServices
{
    private readonly IJournalEntryRepository _repository;
    private readonly TimeProvider _clock;

    public JournalEntryLineServices(IJournalEntryRepository repository, TimeProvider clock)
    {
        _repository = repository;
        _clock = clock;
    }

    // ---- E160 ----

    public async Task<GenericResult<IReadOnlyList<JournalLineDto>>> GetLinesAsync(
        Guid entryId,
        CancellationToken cancellationToken = default)
    {
        var entry = await _repository.GetWithLinesAsync(entryId, cancellationToken);
        if (entry is null)
            return GenericResult<IReadOnlyList<JournalLineDto>>.Failure(JournalEntryErrors.NotFound);

        return GenericResult<IReadOnlyList<JournalLineDto>>.Success(JournalEntryMapper.ToDto(entry).Lines);
    }

    // ---- E161 ----

    public async Task<GenericResult<JournalEntryDto>> AddLineAsync(
        Guid entryId,
        SaveJournalLineDto dto,
        CancellationToken cancellationToken = default)
    {
        var (entry, version, error) = await OpenDraftAsync(entryId, dto.Version, cancellationToken);
        if (error is not null)
            return Failure(error);

        var lineError = await JournalLineChecker.CheckAsync(
            _repository, [(dto.AccountId, dto.Debit, dto.Credit)], cancellationToken);
        if (lineError is not null)
            return Failure(lineError);

        var nextNumber = entry!.Lines.Select(line => line.LineNumber).DefaultIfEmpty(0).Max() + 1;
        _repository.AddLine(new JournalEntryLine
        {
            JournalEntryId = entry.Id,
            LineNumber = nextNumber,
            AccountId = dto.AccountId,
            Debit = dto.Debit,
            Credit = dto.Credit,
            Description = NormalizeOptionalText(dto.Description)
        });

        return await SaveAsync(entry, version, cancellationToken);
    }

    // ---- E162 ----

    public async Task<GenericResult<JournalEntryDto>> UpdateLineAsync(
        Guid entryId,
        Guid lineId,
        SaveJournalLineDto dto,
        CancellationToken cancellationToken = default)
    {
        var (entry, version, error) = await OpenDraftAsync(entryId, dto.Version, cancellationToken);
        if (error is not null)
            return Failure(error);

        var line = entry!.Lines.FirstOrDefault(candidate => candidate.Id == lineId);
        if (line is null)
            return Failure(JournalEntryErrors.LineNotFound);

        var lineError = await JournalLineChecker.CheckAsync(
            _repository, [(dto.AccountId, dto.Debit, dto.Credit)], cancellationToken);
        if (lineError is not null)
            return Failure(lineError);

        line.AccountId = dto.AccountId;
        line.Debit = dto.Debit;
        line.Credit = dto.Credit;
        line.Description = NormalizeOptionalText(dto.Description);

        return await SaveAsync(entry, version, cancellationToken);
    }

    // ---- E163 ----

    public async Task<GenericResult<JournalEntryDto>> RemoveLineAsync(
        Guid entryId,
        Guid lineId,
        string? version,
        CancellationToken cancellationToken = default)
    {
        var (entry, requestedVersion, error) = await OpenDraftAsync(entryId, version, cancellationToken);
        if (error is not null)
            return Failure(error);

        var line = entry!.Lines.FirstOrDefault(candidate => candidate.Id == lineId);
        if (line is null)
            return Failure(JournalEntryErrors.LineNotFound);

        _repository.RemoveLine(line);

        // Keep the numbers 1, 2, 3 ... without gaps. Removing a line that leaves fewer than two is allowed on a
        // Draft. Validate and post will flag it.
        var number = 1;
        foreach (var remaining in entry.Lines
                     .Where(candidate => candidate.Id != lineId)
                     .OrderBy(candidate => candidate.LineNumber)
                     .ThenBy(candidate => candidate.Id))
        {
            remaining.LineNumber = number++;
        }

        return await SaveAsync(entry, requestedVersion, cancellationToken);
    }

    // ---- helpers ----

    /// <summary>Loads the entry for changing and checks the Version and that it is still a Draft.</summary>
    private async Task<(JournalEntry? Entry, byte[] Version, string? Error)> OpenDraftAsync(
        Guid entryId,
        string? version,
        CancellationToken cancellationToken)
    {
        var entry = await _repository.GetWithLinesForUpdateAsync(entryId, cancellationToken);
        if (entry is null)
            return (null, Array.Empty<byte>(), JournalEntryErrors.NotFound);

        if (!VersionToken.TryDecode(version, out var requestedVersion))
            return (null, Array.Empty<byte>(), JournalEntryErrors.InvalidVersion);

        if (!entry.RowVersion.SequenceEqual(requestedVersion))
            return (null, Array.Empty<byte>(), JournalEntryErrors.VersionConflict);

        if (entry.Status != JournalEntryStatuses.Draft)
            return (null, Array.Empty<byte>(), JournalEntryErrors.NotDraft);

        return (entry, requestedVersion, null);
    }

    private async Task<GenericResult<JournalEntryDto>> SaveAsync(
        JournalEntry entry,
        byte[] requestedVersion,
        CancellationToken cancellationToken)
    {
        // Touching the entry makes the database issue an UPDATE even though only lines changed, so the
        // RowVersion moves and the next stale request is refused.
        entry.UpdatedAt = _clock.GetUtcNow().UtcDateTime;
        _repository.SetOriginalRowVersion(entry, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(JournalEntryErrors.VersionConflict);
        }

        var saved = await _repository.GetWithLinesAsync(entry.Id, cancellationToken);
        return saved is null
            ? Failure(JournalEntryErrors.NotFound)
            : GenericResult<JournalEntryDto>.Success(JournalEntryMapper.ToDto(saved));
    }

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static GenericResult<JournalEntryDto> Failure(string error) =>
        GenericResult<JournalEntryDto>.Failure(error);
}
