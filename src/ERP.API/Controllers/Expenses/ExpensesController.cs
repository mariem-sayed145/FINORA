using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Expenses;
using ERP.Application.Services.Interfaces.Expenses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers.Expenses;

/// <summary>
/// Records and reviews company expenses (SRS-FR-046..050, SRS-EXP-001..006).
/// </summary>
/// <remarks>
/// Implements API endpoints E140–E145. Expenses are recorded by Finance; the
/// approval workflow is still marked TBD in the SRS (OQ-02), so approve and
/// reject act on a submitted expense without an additional threshold rule.
/// </remarks>
[ApiController]
[Route("api/v1/expenses")]
[Authorize]
public sealed class ExpensesController : ControllerBase
{
    private static readonly string[] AllowedSortValues =
        ["expenseDate", "amount", "createdAt"];

    private static readonly string[] AllowedStatuses = Enum.GetNames<ERP.Domain.Enums.ExpenseStatus>();

    private readonly IExpenseServices _services;

    public ExpensesController(IExpenseServices services)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
    }

    /// <summary>Lists expenses with filtering, sorting and pagination (E140).</summary>
    /// <param name="query">Filter, sort and pagination parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Expenses.Read)]
    public async Task<ActionResult<PaginatedList<ExpenseDto>>> GetAll(
        [FromQuery] GetExpensesQueryDto query,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateListQuery(query);

        if (validationError is not null)
            return validationError;

        var result = await _services.GetAllAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>Records a new expense (E141).</summary>
    /// <param name="dto">Expense data; the category must exist and be active.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost]
    [Authorize(Policy = PermissionConstants.Expenses.Create)]
    public async Task<ActionResult<ExpenseDto>> Create(
        [FromBody] CreateExpenseDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.CreateAsync(dto, cancellationToken);

        if (!result.IsSuccess || result.Data is null)
            return MapError(result);

        return Created($"/api/v1/expenses/{result.Data.Id}", result.Data);
    }

    /// <summary>Returns one expense by identifier (E142).</summary>
    /// <param name="id">Expense identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Expenses.Read)]
    public async Task<ActionResult<ExpenseDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetByIdAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Updates an expense (E143).</summary>
    /// <param name="id">Expense identifier.</param>
    /// <param name="dto">New values plus the concurrency token from the last read.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Expenses.Update)]
    public async Task<ActionResult<ExpenseDto>> Update(
        Guid id,
        [FromBody] UpdateExpenseDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.UpdateAsync(id, dto, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Approves a recorded expense (E144).</summary>
    /// <param name="id">Expense identifier.</param>
    /// <param name="dto">Concurrency token from the last read.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = PermissionConstants.Expenses.Review)]
    public async Task<ActionResult<ExpenseDto>> Approve(
        Guid id,
        [FromBody] ApproveExpenseDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.ApproveAsync(id, dto, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Rejects a recorded expense with a mandatory reason (E145).</summary>
    /// <param name="id">Expense identifier.</param>
    /// <param name="dto">Reason for the rejection plus the concurrency token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = PermissionConstants.Expenses.Review)]
    public async Task<ActionResult<ExpenseDto>> Reject(
        Guid id,
        [FromBody] RejectExpenseDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.RejectAsync(id, dto, cancellationToken);
        return ToActionResult(result);
    }

    private ActionResult<ExpenseDto> ToActionResult(GenericResult<ExpenseDto> result) =>
        result.IsSuccess && result.Data is not null
            ? Ok(result.Data)
            : MapError(result);

    private ActionResult<ExpenseDto> MapError(GenericResult<ExpenseDto> result) =>
        result.Error switch
        {
            ExpenseErrors.NotFound => NotFound(result),

            ExpenseErrors.VersionConflict or
            ExpenseErrors.RejectedReadOnly => Conflict(result),

            ExpenseErrors.InvalidAmount or
            ExpenseErrors.FutureDate or
            ExpenseErrors.CategoryNotActive or
            ExpenseErrors.InvalidTransition or
            ExpenseErrors.RejectionReasonRequired or
            ExpenseErrors.InvalidContextLink => UnprocessableEntity(result),

            _ => BadRequest(result)
        };

    private static BadRequestObjectResult? ValidateListQuery(
        GetExpensesQueryDto query)
    {
        if (query.PageNumber < 1)
            return new BadRequestObjectResult(
                "PageNumber must be greater than zero.");

        if (query.PageSize is < 1 or > GetExpensesQueryDto.MaximumPageSize)
        {
            return new BadRequestObjectResult(
                $"PageSize must be between 1 and {GetExpensesQueryDto.MaximumPageSize}.");
        }

        if (!AllowedSortValues.Contains(
                query.SortBy,
                StringComparer.OrdinalIgnoreCase))
        {
            return new BadRequestObjectResult(
                $"SortBy must be one of: {string.Join(", ", AllowedSortValues)}.");
        }

        if (!string.IsNullOrWhiteSpace(query.Status) &&
            !AllowedStatuses.Contains(
                query.Status,
                StringComparer.OrdinalIgnoreCase))
        {
            return new BadRequestObjectResult(
                $"Status must be one of: {string.Join(", ", AllowedStatuses)}.");
        }

        if (query.From.HasValue && query.To.HasValue && query.From > query.To)
        {
            return new BadRequestObjectResult(
                "From cannot be later than To.");
        }

        if (query.MinAmount.HasValue &&
            query.MaxAmount.HasValue &&
            query.MinAmount > query.MaxAmount)
        {
            return new BadRequestObjectResult(
                "MinAmount cannot be greater than MaxAmount.");
        }

        return null;
    }
}
