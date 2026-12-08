using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Accounting;
using ERP.Application.Services.Interfaces.Accounting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.Accounting;

/// <summary>Chart of accounts, E146 to E151 (spec section 22.1).</summary>
[ApiController]
[Route("api/v1/chart-of-accounts")]
[Authorize]
public sealed class ChartOfAccountsController : ControllerBase
{
    private readonly IAccountServices _accounts;

    public ChartOfAccountsController(IAccountServices accounts)
    {
        _accounts = accounts;
    }

    /// <summary>E146 - list accounts, with filters, search, sorting and paging.</summary>
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Accounting.AccountsRead)]
    public async Task<ActionResult<PaginatedList<AccountDto>>> GetAll(
        [FromQuery] GetAccountsQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _accounts.GetAllAsync(query, cancellationToken);
        return result.IsSuccess && result.Data is not null ? Ok(result.Data) : MapError(result);
    }

    /// <summary>E147 - create an account.</summary>
    [HttpPost]
    [Authorize(Policy = PermissionConstants.Accounting.AccountsManage)]
    public async Task<ActionResult<AccountDto>> Create(
        [FromBody] CreateAccountDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _accounts.CreateAsync(dto, cancellationToken);

        return result.IsSuccess && result.Data is not null
            ? Created($"/api/v1/chart-of-accounts/{result.Data.Id}", result.Data)
            : MapError(result);
    }

    /// <summary>E148 - get one account.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Accounting.AccountsRead)]
    public async Task<ActionResult<AccountDto>> GetById(Guid id, CancellationToken cancellationToken) =>
        ToActionResult(await _accounts.GetByIdAsync(id, cancellationToken));

    /// <summary>E149 - update name, parent and description (code and type too, until the account has posted lines).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Accounting.AccountsManage)]
    public async Task<ActionResult<AccountDto>> Update(
        Guid id,
        [FromBody] UpdateAccountDto dto,
        CancellationToken cancellationToken) =>
        ToActionResult(await _accounts.UpdateAsync(id, dto, cancellationToken));

    /// <summary>E150 - activate an account.</summary>
    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = PermissionConstants.Accounting.AccountsManage)]
    public async Task<ActionResult<AccountDto>> Activate(
        Guid id,
        [FromBody] AccountStateChangeDto dto,
        CancellationToken cancellationToken) =>
        ToActionResult(await _accounts.ActivateAsync(id, dto, cancellationToken));

    /// <summary>E151 - deactivate an account (refused while Draft entries still use it).</summary>
    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = PermissionConstants.Accounting.AccountsManage)]
    public async Task<ActionResult<AccountDto>> Deactivate(
        Guid id,
        [FromBody] AccountStateChangeDto dto,
        CancellationToken cancellationToken) =>
        ToActionResult(await _accounts.DeactivateAsync(id, dto, cancellationToken));

    private ActionResult<AccountDto> ToActionResult(GenericResult<AccountDto> result) =>
        result.IsSuccess && result.Data is not null ? Ok(result.Data) : MapError(result);

    private ActionResult<T> MapError<T>(GenericResult<T> result) =>
        result.Error switch
        {
            AccountErrors.NotFound or AccountErrors.ParentNotFound => NotFound(result),
            AccountErrors.DuplicateCode or AccountErrors.VersionConflict or AccountErrors.InUse => Conflict(result),
            AccountErrors.HasPostedLines or AccountErrors.ParentCycle => UnprocessableEntity(result),
            _ => BadRequest(result)
        };
}
