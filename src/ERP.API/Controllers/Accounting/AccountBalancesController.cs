using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.DTOs.Accounting;
using ERP.Application.Services.Interfaces.Accounting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.Accounting;

/// <summary>Account balances, E166 and E167 (spec section 22.4).</summary>
[ApiController]
[Route("api/v1/account-balances")]
[Authorize]
public sealed class AccountBalancesController : ControllerBase
{
    private readonly ILedgerServices _ledger;

    public AccountBalancesController(ILedgerServices ledger)
    {
        _ledger = ledger;
    }

    /// <summary>E166 - the balances of the accounts as of a date.</summary>
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Accounting.BalancesRead)]
    public async Task<ActionResult<PaginatedList<AccountBalanceDto>>> GetAll(
        [FromQuery] GetAccountBalancesQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _ledger.GetBalancesAsync(query, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : BadRequest(result);
    }

    /// <summary>E167 - the balance of one account as of a date.</summary>
    [HttpGet("{accountId:guid}")]
    [Authorize(Policy = PermissionConstants.Accounting.BalancesRead)]
    public async Task<ActionResult<AccountBalanceDto>> GetOne(
        Guid accountId,
        [FromQuery] GetAccountBalanceQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _ledger.GetBalanceAsync(accountId, query, cancellationToken);

        if (result.IsSuccess && result.Data is not null)
            return Ok(result.Data);

        if (result.Error == LedgerErrors.AccountNotFound)
            return NotFound(result);

        return BadRequest(result);
    }
}
