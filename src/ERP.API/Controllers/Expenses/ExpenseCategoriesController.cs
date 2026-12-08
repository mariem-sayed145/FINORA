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
/// Manages the expense category catalog used to classify expenses
/// (SRS-FR-047, SRS-EXP-002).
/// </summary>
/// <remarks>
/// Implements API endpoints E135–E139. Deactivating a category never alters the
/// expenses already recorded against it; new expenses simply require an active
/// category.
/// </remarks>
[ApiController]
[Route("api/v1/expense-categories")]
[Authorize]
public sealed class ExpenseCategoriesController : ControllerBase
{
    private static readonly string[] AllowedSortValues = ["name", "code"];
    private static readonly string[] AllowedStatuses = ["active", "inactive"];

    private readonly IExpenseCategoryServices _services;

    public ExpenseCategoriesController(IExpenseCategoryServices services)
    {
        _services = services;
    }

    /// <summary>Lists expense categories with filtering, sorting and pagination (E135).</summary>
    /// <param name="query">Filter, sort and pagination parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Expenses.CategoriesRead)]
    public async Task<ActionResult<PaginatedList<ExpenseCategoryDto>>> GetAll(
        [FromQuery] GetExpenseCategoriesQueryDto query,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateListQuery(query);

        if (validationError is not null)
            return validationError;

        var result = await _services.GetAllAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>Creates a new expense category (E136).</summary>
    /// <param name="dto">Category data; code and name must be unique.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost]
    [Authorize(Policy = PermissionConstants.Expenses.CategoriesManage)]
    public async Task<ActionResult<ExpenseCategoryDto>> Create(
        [FromBody] CreateExpenseCategoryDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.CreateAsync(dto, cancellationToken);

        if (!result.IsSuccess || result.Data is null)
            return MapError(result);

        return Created($"/api/v1/expense-categories/{result.Data.Id}", result.Data);
    }

    /// <summary>Updates code, name and description of a category (E137).</summary>
    /// <param name="id">Category identifier.</param>
    /// <param name="dto">New values plus the concurrency token from the last read.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Expenses.CategoriesManage)]
    public async Task<ActionResult<ExpenseCategoryDto>> Update(
        Guid id,
        [FromBody] UpdateExpenseCategoryDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _services.UpdateAsync(id, dto, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Activates a category so it can be selected on new expenses (E138).</summary>
    /// <param name="id">Category identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = PermissionConstants.Expenses.CategoriesManage)]
    public async Task<ActionResult<ExpenseCategoryDto>> Activate(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _services.ActivateAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Deactivates a category without touching existing expenses (E139).</summary>
    /// <param name="id">Category identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = PermissionConstants.Expenses.CategoriesManage)]
    public async Task<ActionResult<ExpenseCategoryDto>> Deactivate(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _services.DeactivateAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    private ActionResult<ExpenseCategoryDto> ToActionResult(
        GenericResult<ExpenseCategoryDto> result) =>
        result.IsSuccess && result.Data is not null
            ? Ok(result.Data)
            : MapError(result);

    private ActionResult<ExpenseCategoryDto> MapError(
        GenericResult<ExpenseCategoryDto> result) =>
        result.Error switch
        {
            ExpenseCategoryErrors.NotFound => NotFound(result),

            ExpenseCategoryErrors.DuplicateCode or
            ExpenseCategoryErrors.DuplicateName or
            ExpenseCategoryErrors.VersionConflict => Conflict(result),

            _ => BadRequest(result)
        };

    private static BadRequestObjectResult? ValidateListQuery(
        GetExpenseCategoriesQueryDto query)
    {
        if (query.PageNumber < 1)
            return new BadRequestObjectResult(
                "PageNumber must be greater than zero.");

        if (query.PageSize is < 1 or > GetExpenseCategoriesQueryDto.MaximumPageSize)
        {
            return new BadRequestObjectResult(
                $"PageSize must be between 1 and {GetExpenseCategoriesQueryDto.MaximumPageSize}.");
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

        return null;
    }
}
