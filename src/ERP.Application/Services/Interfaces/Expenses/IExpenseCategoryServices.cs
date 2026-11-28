using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Expenses;

namespace ERP.Application.Services.Interfaces.Expenses;

/// <summary>
/// Use cases for managing expense categories (SRS-FR-047, SRS-EXP-002).
/// </summary>
public interface IExpenseCategoryServices
{
    /// <summary>Returns a filtered, sorted and paginated page of categories (E135).</summary>
    Task<PaginatedList<ExpenseCategoryDto>> GetAllAsync(
        GetExpenseCategoriesQueryDto query,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a new active category (E136).</summary>
    Task<GenericResult<ExpenseCategoryDto>> CreateAsync(
        CreateExpenseCategoryDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Updates code, name and description (E137).</summary>
    Task<GenericResult<ExpenseCategoryDto>> UpdateAsync(
        Guid id,
        UpdateExpenseCategoryDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Marks a category as selectable on new expenses (E138).</summary>
    Task<GenericResult<ExpenseCategoryDto>> ActivateAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a category as no longer selectable (E139). Existing expenses keep
    /// their reference to it.
    /// </summary>
    Task<GenericResult<ExpenseCategoryDto>> DeactivateAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
