using ERP.Application.Common.Models;
using ERP.Application.DTOs.Audit;

namespace ERP.Application.Services.Interfaces.Audit;

/// <summary>
/// Application service exposing read-only access to the audit trail
/// (SRS-FR-082, SRS-AUD-003, SRS-AUD-006).
/// </summary>
public interface IAuditLogServices
{
    /// <summary>
    /// Returns a filtered, sorted and paginated page of audit records for the
    /// search endpoint E189.
    /// </summary>
    /// <param name="query">Validated filter/sort/pagination parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<PaginatedList<AuditLogDto>> GetAllAsync(
        GetAuditLogsQueryDto query,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a single audit record, including its full old/new value snapshots,
    /// for the detail endpoint E190.
    /// </summary>
    /// <param name="id">Audit record identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The record, or <c>null</c> when it does not exist.</returns>
    Task<AuditLogDto?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
