using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.DTOs.Accounting;
using ERP.Application.Services.Interfaces.Accounting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.Accounting;

/// <summary>General ledger, E165 (spec section 22.3).</summary>
[ApiController]
[Route("api/v1/ledger")]
[Authorize]
public sealed class LedgerController : ControllerBase
{
    private readonly ILedgerServices _ledger;

    public LedgerController(ILedgerServices ledger)
    {
        _ledger = ledger;
    }

    /// <summary>E165 - the movements of one account in a period (from and to are required), with running balance.</summary>
    [HttpGet("accounts/{accountId:guid}")]
    [Authorize(Policy = PermissionConstants.Accounting.LedgerRead)]
    public async Task<ActionResult<LedgerDto>> GetAccountLedger(
        Guid accountId,
        [FromQuery] GetLedgerQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _ledger.GetLedgerAsync(accountId, query, cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        if (result.Error == LedgerErrors.AccountNotFound)
            return NotFound(result);

        return BadRequest(result);
    }
}
