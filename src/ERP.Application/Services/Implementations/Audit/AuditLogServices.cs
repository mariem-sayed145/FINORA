using ERP.Application.Common.Models;
using ERP.Application.DTOs.Audit;
using ERP.Application.Repositories.Audit;
using ERP.Application.Services.Interfaces.Audit;
using ERP.Domain.Entities.Audit;

namespace ERP.Application.Services.Implementations.Audit;

/// <summary>
/// Default implementation of <see cref="IAuditLogServices"/>.
/// </summary>
/// <remarks>
/// The service is deliberately read-only: audit records are append-only
/// (SRS-AUD-005) and are written internally by the audited operations.
/// </remarks>
public sealed class AuditLogServices : IAuditLogServices
{
    private readonly IAuditLogRepository _repository;

    public AuditLogServices(IAuditLogRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    /// <inheritdoc />
    public async Task<PaginatedList<AuditLogDto>> GetAllAsync(
        GetAuditLogsQueryDto query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var result = await _repository.GetPagedAsync(
            query,
            query.PageSize,
            cancellationToken);

        // List responses intentionally omit OldValues/NewValues (API spec §27:
        // those payloads are only exposed through the detail endpoint).
        var items = result.Items
            .Select(a => Map(a, includeSnapshots: false))
            .ToList();

        return new PaginatedList<AuditLogDto>(
            items,
            result.TotalCount,
            result.PageNumber,
            result.PageSize);
    }

    /// <inheritdoc />
    public async Task<AuditLogDto?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
            return null;

        var record = await _repository.GetByIdAsync(id, cancellationToken);

        return record is null
            ? null
            : Map(record, includeSnapshots: true);
    }

    private static AuditLogDto Map(AuditLog source, bool includeSnapshots)
    {
        return new AuditLogDto
        {
            Id = source.Id,
            ActorId = source.ActorId,
            Action = source.Action,
            EntityType = source.EntityType,
            EntityId = source.EntityId,
            OldValues = includeSnapshots ? source.OldValues : null,
            NewValues = includeSnapshots ? source.NewValues : null,
            OccurredAt = source.OccurredAt,
            CorrelationId = source.CorrelationId
        };
    }
}
