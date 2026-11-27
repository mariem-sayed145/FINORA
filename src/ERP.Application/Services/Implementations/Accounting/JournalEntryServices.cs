using System.Text.Json;
using ERP.Application.Common;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Exceptions;
using ERP.Application.Common.Idempotency;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Accounting;
using ERP.Application.Repositories.Accounting;
using ERP.Application.Repositories.Audit;
using ERP.Application.Services.Interfaces.Accounting;
using ERP.Domain.Entities.Accounting;
using ERP.Domain.Entities.Audit;

namespace ERP.Application.Services.Implementations.Accounting;

/// <summary>Journal entries: the list, drafts, delete, validate and source (E152 to E157 and E164).</summary>
public class JournalEntryServices : IJournalEntryServices
{
    /// <summary>Fields a client may not send. The server decides them (spec E153).</summary>
    private static readonly string[] ForbiddenFields = ["status", "entryNumber", "sourceType", "sourceId"];

    private static readonly Dictionary<string, string> SortFields = new(StringComparer.OrdinalIgnoreCase)
    {
        ["entryDate"] = "entryDate",
        ["entryNumber"] = "entryNumber",
        ["createdAt"] = "createdAt",
        ["status"] = "status"
    };

    private readonly IJournalEntryRepository _repository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly TimeProvider _clock;
    private readonly IIdempotentCommandRunner _idempotency;

    public JournalEntryServices(
        IJournalEntryRepository repository,
        IAuditLogRepository auditLogRepository,
        TimeProvider clock,
        IIdempotentCommandRunner idempotency)
    {
        _repository = repository;
        _auditLogRepository = auditLogRepository;
        _clock = clock;
        _idempotency = idempotency;
    }

    // ---- E152 ----

    public async Task<GenericResult<PaginatedList<JournalEntrySummaryDto>>> GetAllAsync(
        GetJournalEntriesQueryDto query,
        CancellationToken cancellationToken = default)
    {
        if (query.Page < 1 || query.PageSize < 1 || query.PageSize > GetJournalEntriesQueryDto.MaximumPageSize)
            return ListFailure(JournalEntryErrors.InvalidPaging);

        var direction = query.SortDirection?.Trim().ToLowerInvariant() ?? "asc";
        if (!SortFields.TryGetValue(query.SortBy?.Trim() ?? "entryDate", out var sortBy) ||
            direction is not ("asc" or "desc"))
            return ListFailure(JournalEntryErrors.InvalidSort);

        string? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!JournalEntryStatuses.TryNormalize(query.Status, out var normalizedStatus))
                return ListFailure(JournalEntryErrors.InvalidStatus);
            status = normalizedStatus;
        }

        string? sourceType = null;
        if (!string.IsNullOrWhiteSpace(query.SourceType))
        {
            if (!JournalSourceTypes.TryNormalize(query.SourceType, out var normalizedSource))
                return ListFailure(JournalEntryErrors.InvalidSourceType);
            sourceType = normalizedSource;
        }

        if (query.From is { } fromDate && query.To is { } toDate && fromDate > toDate)
            return ListFailure(JournalEntryErrors.InvalidPeriod);

        var filter = new JournalEntryFilter(
            status,
            query.From,
            query.To,
            sourceType,
            query.SourceId,
            query.AccountId,
            query.CreatedBy,
            string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
            sortBy,
            direction == "desc",
            query.Page,
            query.PageSize);

        var rows = await _repository.GetSummariesAsync(filter, cancellationToken);

        var page = new PaginatedList<JournalEntrySummaryDto>(
            rows.Items.Select(JournalEntryMapper.ToSummaryDto).ToList(),
            rows.TotalCount,
            rows.PageNumber,
            rows.PageSize);

        return GenericResult<PaginatedList<JournalEntrySummaryDto>>.Success(page);
    }

    // ---- E154 ----

    public Task<GenericResult<JournalEntryDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        LoadAsync(id, cancellationToken);

    // ---- E153 ----

    public async Task<GenericResult<JournalEntryDto>> CreateAsync(
        CreateJournalEntryDto dto,
        CancellationToken cancellationToken = default)
    {
        if (HasForbiddenField(dto.ExtraProperties))
            return Failure(JournalEntryErrors.FieldNotAllowed);

        if (dto.EntryDate is not { } entryDate)
            return Failure(JournalEntryErrors.EntryDateRequired);

        if (dto.Lines.Count < JournalEntryCalculator.MinimumLines)
            return Failure(JournalEntryErrors.TooFewLines);

        var lineError = await JournalLineChecker.CheckAsync(
            _repository,
            dto.Lines.Select(line => (line.AccountId, line.Debit, line.Credit)).ToList(),
            cancellationToken);
        if (lineError is not null)
            return Failure(lineError);

        var entry = new JournalEntry
        {
            EntryNumber = await _repository.GetNextEntryNumberAsync(cancellationToken),
            EntryDate = entryDate,
            Status = JournalEntryStatuses.Draft,
            SourceType = JournalSourceTypes.Manual,
            SourceId = null,
            Reference = NormalizeOptionalText(dto.Reference),
            Description = NormalizeOptionalText(dto.Description)
        };

        AddLines(entry, dto.Lines);

        await _repository.AddAsync(entry, cancellationToken);
        await _auditLogRepository.AddAsync(
            NewAudit("JournalEntryCreated", entry.Id, null, new
            {
                entry.EntryNumber,
                entry.Status,
                LineCount = dto.Lines.Count
            }),
            cancellationToken);

        // The entry, its lines and the audit record are saved together or not at all.
        await _repository.SaveChangesAsync(cancellationToken);

        return await LoadAsync(entry.Id, cancellationToken);
    }

    // ---- E155 ----

    public async Task<GenericResult<JournalEntryDto>> UpdateAsync(
        Guid id,
        UpdateJournalEntryDto dto,
        CancellationToken cancellationToken = default)
    {
        if (HasForbiddenField(dto.ExtraProperties))
            return Failure(JournalEntryErrors.FieldNotAllowed);

        var entry = await _repository.GetWithLinesForUpdateAsync(id, cancellationToken);
        if (entry is null)
            return Failure(JournalEntryErrors.NotFound);

        if (!VersionToken.TryDecode(dto.Version, out var requestedVersion))
            return Failure(JournalEntryErrors.InvalidVersion);
        if (!entry.RowVersion.SequenceEqual(requestedVersion))
            return Failure(JournalEntryErrors.VersionConflict);

        // Posted and reversed entries are never edited. Corrections are made by reversing them (SRS-FR-055).
        if (entry.Status != JournalEntryStatuses.Draft)
            return Failure(JournalEntryErrors.NotDraft);

        if (dto.EntryDate is not { } entryDate)
            return Failure(JournalEntryErrors.EntryDateRequired);

        if (dto.Lines is not null)
        {
            if (dto.Lines.Count < JournalEntryCalculator.MinimumLines)
                return Failure(JournalEntryErrors.TooFewLines);

            var lineError = await JournalLineChecker.CheckAsync(
                _repository,
                dto.Lines.Select(line => (line.AccountId, line.Debit, line.Credit)).ToList(),
                cancellationToken);
            if (lineError is not null)
                return Failure(lineError);
        }

        var oldValues = new { entry.EntryDate, entry.Reference, entry.Description, LineCount = entry.Lines.Count };

        entry.EntryDate = entryDate;
        entry.Reference = NormalizeOptionalText(dto.Reference);
        entry.Description = NormalizeOptionalText(dto.Description);

        if (dto.Lines is not null)
        {
            foreach (var existing in entry.Lines.ToList())
                _repository.RemoveLine(existing);

            var lineNumber = 1;
            foreach (var input in dto.Lines)
                _repository.AddLine(NewLine(entry.Id, lineNumber++, input.AccountId, input.Debit, input.Credit, input.Description));
        }

        // Touching the entry makes the database issue an UPDATE even when only lines changed, which moves the
        // RowVersion. That is what makes the Version check work for line changes.
        entry.UpdatedAt = _clock.GetUtcNow().UtcDateTime;
        _repository.SetOriginalRowVersion(entry, requestedVersion);

        await _auditLogRepository.AddAsync(
            NewAudit("JournalEntryUpdated", entry.Id, oldValues, new
            {
                entry.EntryDate,
                entry.Reference,
                entry.Description,
                LineCount = dto.Lines?.Count ?? entry.Lines.Count
            }),
            cancellationToken);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(JournalEntryErrors.VersionConflict);
        }

        return await LoadAsync(id, cancellationToken);
    }

    // ---- E156 ----

    public async Task<Result> DeleteAsync(
        Guid id,
        string? version,
        CancellationToken cancellationToken = default)
    {
        var entry = await _repository.GetWithLinesForUpdateAsync(id, cancellationToken);
        if (entry is null)
            return Result.Failure(JournalEntryErrors.NotFound);

        if (!VersionToken.TryDecode(version, out var requestedVersion))
            return Result.Failure(JournalEntryErrors.InvalidVersion);
        if (!entry.RowVersion.SequenceEqual(requestedVersion))
            return Result.Failure(JournalEntryErrors.VersionConflict);

        // Posted entries are never deleted. Corrections use reversal (SRS-JE-003).
        if (entry.Status != JournalEntryStatuses.Draft)
            return Result.Failure(JournalEntryErrors.NotDraft);

        // A draft that belongs to an invoice, payment or expense is managed by that transaction.
        if (entry.SourceType != JournalSourceTypes.Manual)
            return Result.Failure(JournalEntryErrors.SystemGenerated);

        var oldValues = new { entry.EntryNumber, entry.Status, LineCount = entry.Lines.Count };

        _repository.SetOriginalRowVersion(entry, requestedVersion);
        _repository.RemoveWithLines(entry);
        await _auditLogRepository.AddAsync(
            NewAudit("JournalEntryDeleted", entry.Id, oldValues, null),
            cancellationToken);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Result.Failure(JournalEntryErrors.VersionConflict);
        }

        return Result.Success;
    }

    // ---- E157 ----

    public async Task<GenericResult<JournalEntryValidationDto>> ValidateAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var entry = await _repository.GetWithLinesAsync(id, cancellationToken);
        if (entry is null)
            return GenericResult<JournalEntryValidationDto>.Failure(JournalEntryErrors.NotFound);

        var issues = JournalEntryCalculator.FindPostingIssues(entry);
        var totalDebit = JournalEntryCalculator.TotalDebit(entry.Lines);
        var totalCredit = JournalEntryCalculator.TotalCredit(entry.Lines);

        return GenericResult<JournalEntryValidationDto>.Success(new JournalEntryValidationDto
        {
            IsValid = issues.Count == 0,
            IsBalanced = totalDebit == totalCredit,
            Difference = Math.Abs(totalDebit - totalCredit),
            Errors = issues
        });
    }

    // ---- E158 ----

    public async Task<IdempotentResult<JournalEntryDto>> PostAsync(
        Guid id,
        string? idempotencyKey,
        PostJournalEntryDto dto,
        CancellationToken cancellationToken = default)
    {
        var keyError = IdempotencyRules.Validate(idempotencyKey);
        if (keyError is not null)
            return Rejected(keyError, 200);

        return await _idempotency.RunAsync(
            new IdempotencyRequest(idempotencyKey!, "POST journal-entries/post", $"{id}|{dto.Version}", 200),
            ct => PostCoreAsync(id, dto, ct),
            cancellationToken);
    }

    private async Task<GenericResult<JournalEntryDto>> PostCoreAsync(
        Guid id,
        PostJournalEntryDto dto,
        CancellationToken cancellationToken)
    {
        var entry = await _repository.GetWithLinesForUpdateAsync(id, cancellationToken);
        if (entry is null)
            return Failure(JournalEntryErrors.NotFound);

        // An entry that is already Posted (or Reversed) answers 422, before the version is looked at.
        if (entry.Status != JournalEntryStatuses.Draft)
            return Failure(JournalEntryErrors.AlreadyPosted);

        if (!VersionToken.TryDecode(dto.Version, out var requestedVersion))
            return Failure(JournalEntryErrors.InvalidVersion);
        if (!entry.RowVersion.SequenceEqual(requestedVersion))
            return Failure(JournalEntryErrors.VersionConflict);

        var issues = JournalEntryCalculator.FindPostingIssues(entry);
        if (issues.Count > 0)
        {
            var code = issues[0].Code == JournalEntryErrors.TooFewLines
                ? JournalEntryErrors.NotEnoughLines
                : issues[0].Code;
            return Failure(JournalEntryErrors.With(code, string.Join(" ", issues.Select(issue => issue.Message))));
        }

        var now = _clock.GetUtcNow().UtcDateTime;
        var oldStatus = entry.Status;

        entry.Status = JournalEntryStatuses.Posted;
        entry.PostedAt = now;
        entry.UpdatedAt = now;
        _repository.SetOriginalRowVersion(entry, requestedVersion);

        await _auditLogRepository.AddAsync(
            NewAudit("JournalEntryPosted", entry.Id, new { Status = oldStatus }, new
            {
                entry.EntryNumber,
                entry.Status,
                TotalDebit = JournalEntryCalculator.TotalDebit(entry.Lines),
                TotalCredit = JournalEntryCalculator.TotalCredit(entry.Lines)
            }),
            cancellationToken);

        try
        {
            // The status change and the audit record are saved together or not at all.
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(JournalEntryErrors.VersionConflict);
        }

        return await LoadAsync(id, cancellationToken);
    }

    // ---- E159 ----

    public async Task<IdempotentResult<JournalEntryDto>> ReverseAsync(
        Guid id,
        string? idempotencyKey,
        ReverseJournalEntryDto dto,
        CancellationToken cancellationToken = default)
    {
        var keyError = IdempotencyRules.Validate(idempotencyKey);
        if (keyError is not null)
            return Rejected(keyError, 201);

        var reason = NormalizeOptionalText(dto.Reason);
        if (reason is null)
            return Rejected(JournalEntryErrors.ReasonRequired, 201);

        var payload = $"{id}|{reason}|{dto.ReversalDate:yyyy-MM-dd}|{dto.Version}";

        return await _idempotency.RunAsync(
            new IdempotencyRequest(idempotencyKey!, "POST journal-entries/reverse", payload, 201),
            ct => ReverseCoreAsync(id, reason, dto, ct),
            cancellationToken);
    }

    private async Task<GenericResult<JournalEntryDto>> ReverseCoreAsync(
        Guid id,
        string reason,
        ReverseJournalEntryDto dto,
        CancellationToken cancellationToken)
    {
        var original = await _repository.GetWithLinesForUpdateAsync(id, cancellationToken);
        if (original is null)
            return Failure(JournalEntryErrors.NotFound);

        if (original.Status == JournalEntryStatuses.Draft)
            return Failure(JournalEntryErrors.NotPosted);
        if (original.Status == JournalEntryStatuses.Reversed)
            return Failure(JournalEntryErrors.AlreadyReversed);
        if (original.ReversalOfJournalEntryId is not null)
            return Failure(JournalEntryErrors.CannotReverseReversal);

        if (!VersionToken.TryDecode(dto.Version, out var requestedVersion))
            return Failure(JournalEntryErrors.InvalidVersion);
        if (!original.RowVersion.SequenceEqual(requestedVersion))
            return Failure(JournalEntryErrors.VersionConflict);

        var now = _clock.GetUtcNow().UtcDateTime;
        var reversalDate = dto.ReversalDate ?? DateOnly.FromDateTime(now);

        var reversal = new JournalEntry
        {
            EntryNumber = await _repository.GetNextEntryNumberAsync(cancellationToken),
            EntryDate = reversalDate,
            Status = JournalEntryStatuses.Posted,
            // The reversal keeps the source link, so reports built from the source net to zero.
            SourceType = original.SourceType,
            SourceId = original.SourceId,
            Reference = original.Reference,
            Description = Truncate($"Reversal of {original.EntryNumber}: {reason}", 1000),
            ManualEntryReason = reason,
            PostedAt = now,
            ReversalOfJournalEntryId = original.Id
        };

        // Same lines, debit and credit swapped. An inactive account does not block a reversal.
        var lineNumber = 1;
        foreach (var line in original.Lines.OrderBy(l => l.LineNumber).ThenBy(l => l.Id))
        {
            reversal.Lines.Add(NewLine(reversal.Id, lineNumber++, line.AccountId, line.Credit, line.Debit, line.Description));
        }

        original.Status = JournalEntryStatuses.Reversed;
        original.UpdatedAt = now;
        _repository.SetOriginalRowVersion(original, requestedVersion);

        await _repository.AddAsync(reversal, cancellationToken);

        await _auditLogRepository.AddAsync(
            NewAudit("JournalEntryReversed", original.Id, new { Status = JournalEntryStatuses.Posted }, new
            {
                original.Status,
                ReversalEntryId = reversal.Id,
                ReversalEntryNumber = reversal.EntryNumber,
                Reason = reason
            }),
            cancellationToken);
        await _auditLogRepository.AddAsync(
            NewAudit("JournalEntryReversalPosted", reversal.Id, null, new
            {
                reversal.EntryNumber,
                reversal.Status,
                ReversesEntryId = original.Id,
                reversal.EntryDate
            }),
            cancellationToken);

        try
        {
            // The new entry, the status change and both audit records are saved together or not at all.
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(JournalEntryErrors.VersionConflict);
        }

        return await LoadAsync(reversal.Id, cancellationToken);
    }

    // ---- E164 ----

    public async Task<GenericResult<SourceReferenceDto>> GetSourceAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var entry = await _repository.GetByIdAsync(id, cancellationToken);
        if (entry is null)
            return GenericResult<SourceReferenceDto>.Failure(JournalEntryErrors.NotFound);

        if (entry.SourceType == JournalSourceTypes.Manual || entry.SourceId is not { } sourceId)
        {
            return GenericResult<SourceReferenceDto>.Success(new SourceReferenceDto
            {
                SourceType = entry.SourceType,
                SourceId = entry.SourceId,
                DisplayReference = entry.Reference ?? entry.EntryNumber,
                Link = null
            });
        }

        var display = await _repository.GetSourceDisplayReferenceAsync(entry.SourceType, sourceId, cancellationToken);

        return GenericResult<SourceReferenceDto>.Success(new SourceReferenceDto
        {
            SourceType = entry.SourceType,
            SourceId = sourceId,
            DisplayReference = display ?? sourceId.ToString(),
            Link = new SourceLinkDto { Resource = ResourceFor(entry.SourceType), Id = sourceId }
        });
    }

    // ---- helpers ----

    private async Task<GenericResult<JournalEntryDto>> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var entry = await _repository.GetWithLinesAsync(id, cancellationToken);
        return entry is null
            ? Failure(JournalEntryErrors.NotFound)
            : GenericResult<JournalEntryDto>.Success(JournalEntryMapper.ToDto(entry));
    }

    private static void AddLines(JournalEntry entry, IEnumerable<JournalLineInputDto> inputs)
    {
        var lineNumber = 1;
        foreach (var input in inputs)
        {
            entry.Lines.Add(
                NewLine(entry.Id, lineNumber++, input.AccountId, input.Debit, input.Credit, input.Description));
        }
    }

    private static JournalEntryLine NewLine(
        Guid entryId,
        int lineNumber,
        Guid accountId,
        decimal debit,
        decimal credit,
        string? description) => new()
    {
        JournalEntryId = entryId,
        LineNumber = lineNumber,
        AccountId = accountId,
        Debit = debit,
        Credit = credit,
        Description = NormalizeOptionalText(description)
    };

    private AuditLog NewAudit(string action, Guid entryId, object? oldValues, object? newValues) => new()
    {
        Action = action,
        EntityType = nameof(JournalEntry),
        EntityId = entryId.ToString(),
        OldValues = oldValues is null ? null : JsonSerializer.Serialize(oldValues),
        NewValues = newValues is null ? null : JsonSerializer.Serialize(newValues),
        OccurredAt = _clock.GetUtcNow().UtcDateTime
    };

    private static bool HasForbiddenField(Dictionary<string, JsonElement>? extraProperties) =>
        extraProperties is not null &&
        extraProperties.Keys.Any(key => ForbiddenFields.Contains(key, StringComparer.OrdinalIgnoreCase));

    private static string ResourceFor(string sourceType) => sourceType switch
    {
        JournalSourceTypes.Invoice => "invoices",
        JournalSourceTypes.Payment => "payments",
        JournalSourceTypes.Expense => "expenses",
        _ => sourceType.ToLowerInvariant()
    };

    private static IdempotentResult<JournalEntryDto> Rejected(string error, int statusCode) =>
        new(Failure(error), false, statusCode);

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static GenericResult<JournalEntryDto> Failure(string error) =>
        GenericResult<JournalEntryDto>.Failure(error);

    private static GenericResult<PaginatedList<JournalEntrySummaryDto>> ListFailure(string error) =>
        GenericResult<PaginatedList<JournalEntrySummaryDto>>.Failure(error);
}
