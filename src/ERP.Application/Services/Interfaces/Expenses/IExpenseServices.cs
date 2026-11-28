using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Expenses;

namespace ERP.Application.Services.Interfaces.Expenses;

/// <summary>
/// Use cases for recording and reviewing company expenses
/// (SRS-FR-046..050, SRS-EXP-001..006).
/// </summary>
public interface IExpenseServices
{
    /// <summary>Returns a filtered, sorted and paginated page of expenses (E140).</summary>
    Task<PaginatedList<ExpenseDto>> GetAllAsync(
        GetExpensesQueryDto query,
        CancellationToken cancellationToken = default);

    /// <summary>Records a new expense in the Recorded state (E141).</summary>
    Task<GenericResult<ExpenseDto>> CreateAsync(
        CreateExpenseDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Returns one expense by identifier (E142).</summary>
    Task<GenericResult<ExpenseDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Updates the editable fields of an expense (E143).</summary>
    Task<GenericResult<ExpenseDto>> UpdateAsync(
        Guid id,
        UpdateExpenseDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Approves a recorded expense (E144).</summary>
    Task<GenericResult<ExpenseDto>> ApproveAsync(
        Guid id,
        ApproveExpenseDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Rejects a recorded expense with a mandatory reason (E145).</summary>
    Task<GenericResult<ExpenseDto>> RejectAsync(
        Guid id,
        RejectExpenseDto dto,
        CancellationToken cancellationToken = default);
}
