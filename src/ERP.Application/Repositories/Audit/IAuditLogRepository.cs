using ERP.Application.Common.Models;
using ERP.Application.DTOs.Audit;
using ERP.Domain.Entities.Audit;

namespace ERP.Application.Repositories.Audit;

/// <summary>
/// Read access to the append-only audit trail (SRS-AUD-005).
/// </summary>
/// <remarks>
/// The audit module is read-only from the application perspective: no write,
/// update or delete operation is exposed. Records are created internally by
/// the audited operations themselves.
/// </remarks>
public interface IAuditLogRepository : IGenericRepository<AuditLog>
{
    /// <summary>
    /// Returns a page of audit records filtered and sorted according to
    /// <paramref name="query"/>.
    /// </summary>
    /// <param name="query">Filters, sorting and pagination parameters.</param>
    /// <param name="pageSize">Effective page size already normalized by the caller.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A paginated list of matching audit records.</returns>
    Task<PaginatedList<AuditLog>> GetPagedAsync(
        GetAuditLogsQueryDto query,
        int pageSize,
        CancellationToken cancellationToken = default);
}
