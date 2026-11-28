using ERP.Application.Common.Results;
using ERP.Application.DTOs.Accounting;

namespace ERP.Application.Services.Interfaces.Accounting;

public interface IReconciliationServices
{
    /// <summary>E169 - open invoices against the receivable account.</summary>
    Task<GenericResult<ReconciliationDto>> ReconcileAsync(
        GetReconciliationQueryDto query,
        CancellationToken cancellationToken = default);
}
