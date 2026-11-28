using ERP.Application.Common.Errors;
using ERP.Application.DTOs.Accounting;
using ERP.Application.Services.Interfaces.Accounting;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.Accounting;

/// <summary>Reconciliation, E169 (spec section 22.6).</summary>
// TODO(auth): permission Accounting.Reconcile (role FIN).
[ApiController]
[Route("api/v1/accounting/reconciliation")]
public sealed class ReconciliationController : ControllerBase
{
    private readonly IReconciliationServices _reconciliation;

    public ReconciliationController(IReconciliationServices reconciliation)
    {
        _reconciliation = reconciliation;
    }

    /// <summary>E169 - open invoices against the receivable account (1200).</summary>
    [HttpGet]
    public async Task<ActionResult<ReconciliationDto>> Get(
        [FromQuery] GetReconciliationQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _reconciliation.ReconcileAsync(query, cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        if (result.Error == LedgerErrors.ReceivableMappingNotConfigured)
            return UnprocessableEntity(result);

        return BadRequest(result);
    }
}
