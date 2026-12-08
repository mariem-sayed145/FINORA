using ERP.Application.Abstractions.Identity;
using ERP.Application.DTOs.Accounting;
using ERP.Application.Services.Interfaces.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.Accounting;

/// <summary>Trial balance, E168 (spec section 22.5).</summary>
[ApiController]
[Route("api/v1/trial-balance")]
[Authorize]
public sealed class TrialBalanceController : ControllerBase
{
    private readonly IReportServices _reports;

    public TrialBalanceController(IReportServices reports)
    {
        _reports = reports;
    }

    /// <summary>
    /// E168 - the trial balance, either as of a date (asOfDate) or for a period (from and to). It uses the same
    /// calculation as the report E176, so the two always show identical figures (AC-05).
    /// </summary>
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Accounting.TrialBalanceRead)]
    public async Task<ActionResult<TrialBalanceDto>> Get(
        [FromQuery] GetTrialBalanceQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _reports.GetTrialBalanceAsync(query, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : BadRequest(result);
    }
}
