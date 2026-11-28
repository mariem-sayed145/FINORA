using System.Linq.Expressions;
using AutoMapper;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Exceptions;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Expenses;
using ERP.Application.Repositories.Expenses;
using ERP.Application.Services.Interfaces.Expenses;
using ERP.Domain.Entities.Expenses;
using ERP.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP.Application.Services.Implementations.Expenses;

/// <summary>
/// Default implementation of <see cref="IExpenseServices"/>.
/// </summary>
/// <remarks>
/// The lifecycle implemented here follows the SRS-EXP-003 proposal:
/// an expense is recorded as <c>Submitted</c> and may then move to
/// <c>Approved</c> or <c>Rejected</c>. Rejected expenses are read-only.
/// </remarks>
public sealed class ExpenseServices : IExpenseServices
{
    private const string ReferencePrefix = "EXP";

    private readonly IExpenseRepository _repository;
    private readonly IExpenseCategoryRepository _categoryRepository;
    private readonly IMapper _mapper;

    public ExpenseServices(
        IExpenseRepository repository,
        IExpenseCategoryRepository categoryRepository,
        IMapper mapper)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _categoryRepository = categoryRepository ??
            throw new ArgumentNullException(nameof(categoryRepository));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    /// <inheritdoc />
    public async Task<PaginatedList<ExpenseDto>> GetAllAsync(
        GetExpensesQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var expenses = await _repository.GetAllAsync(
            query.PageNumber,
            query.PageSize,
            BuildPredicate(query),
            items => ApplySorting(items, query.SortBy, query.Descending),
            cancellationToken);

        return new PaginatedList<ExpenseDto>(
            _mapper.Map<IReadOnlyList<ExpenseDto>>(expenses.Items),
            expenses.TotalCount,
            expenses.PageNumber,
            expenses.PageSize);
    }

    /// <inheritdoc />
    public async Task<GenericResult<ExpenseDto>> CreateAsync(
        CreateExpenseDto dto,
        CancellationToken cancellationToken = default)
    {
        if (dto.Amount <= 0)
            return Failure(ExpenseErrors.InvalidAmount);

        if (dto.ExpenseDate > DateOnly.FromDateTime(DateTime.UtcNow))
            return Failure(ExpenseErrors.FutureDate);

        var categoryError = await ValidateCategoryAsync(dto.CategoryId, cancellationToken);
        if (categoryError is not null)
            return Failure(categoryError);

        var expense = _mapper.Map<Expense>(dto);
        expense.ReferenceNumber = string.IsNullOrWhiteSpace(dto.ReferenceNumber)
            ? await GenerateReferenceNumberAsync(cancellationToken)
            : dto.ReferenceNumber.Trim();
        expense.Status = ExpenseStatus.Submitted;
        expense.CreatedAt = DateTime.UtcNow;

        await _repository.AddAsync(expense, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return Success(expense);
    }

    /// <inheritdoc />
    public async Task<GenericResult<ExpenseDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var expense = await _repository.GetByIdAsync(id, cancellationToken);

        return expense is null
            ? Failure(ExpenseErrors.NotFound)
            : Success(expense);
    }

    /// <inheritdoc />
    public async Task<GenericResult<ExpenseDto>> UpdateAsync(
        Guid id,
        UpdateExpenseDto dto,
        CancellationToken cancellationToken = default)
    {
        var expense = await _repository.GetByIdForUpdateAsync(id, cancellationToken);
        if (expense is null)
            return Failure(ExpenseErrors.NotFound);

        if (!TryDecodeVersion(dto.Version, out var requestedVersion))
            return Failure(ExpenseErrors.InvalidVersion);

        if (!expense.RowVersion.SequenceEqual(requestedVersion))
            return Failure(ExpenseErrors.VersionConflict);

        if (expense.Status == ExpenseStatus.Rejected)
            return Failure(ExpenseErrors.RejectedReadOnly);

        if (dto.Amount <= 0)
            return Failure(ExpenseErrors.InvalidAmount);

        if (dto.ExpenseDate > DateOnly.FromDateTime(DateTime.UtcNow))
            return Failure(ExpenseErrors.FutureDate);

        var categoryError = await ValidateCategoryAsync(dto.CategoryId, cancellationToken);
        if (categoryError is not null)
            return Failure(categoryError);

        expense.Amount = dto.Amount;
        expense.ExpenseDate = dto.ExpenseDate;
        expense.ExpenseCategoryId = dto.CategoryId;
        expense.Description = dto.Description.Trim();
        expense.CurrencyCode = NormalizeOptionalText(dto.CurrencyCode);
        expense.EmployeeId = dto.EmployeeId;
        expense.ContractId = dto.ContractId;
        expense.AssignmentId = dto.AssignmentId;

        if (!string.IsNullOrWhiteSpace(dto.ReferenceNumber))
            expense.ReferenceNumber = dto.ReferenceNumber.Trim();

        _repository.SetOriginalRowVersion(expense, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(ExpenseErrors.VersionConflict);
        }

        return Success(expense);
    }

    /// <inheritdoc />
    public async Task<GenericResult<ExpenseDto>> ApproveAsync(
        Guid id,
        ApproveExpenseDto dto,
        CancellationToken cancellationToken = default)
    {
        var expense = await _repository.GetByIdForUpdateAsync(id, cancellationToken);
        if (expense is null)
            return Failure(ExpenseErrors.NotFound);

        if (!TryDecodeVersion(dto.Version, out var requestedVersion))
            return Failure(ExpenseErrors.InvalidVersion);

        if (!expense.RowVersion.SequenceEqual(requestedVersion))
            return Failure(ExpenseErrors.VersionConflict);

        if (expense.Status != ExpenseStatus.Submitted && expense.Status != ExpenseStatus.Draft)
            return Failure(ExpenseErrors.InvalidTransition);

        expense.Status = ExpenseStatus.Approved;
        _repository.SetOriginalRowVersion(expense, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(ExpenseErrors.VersionConflict);
        }

        return Success(expense);
    }

    /// <inheritdoc />
    public async Task<GenericResult<ExpenseDto>> RejectAsync(
        Guid id,
        RejectExpenseDto dto,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Reason))
            return Failure(ExpenseErrors.RejectionReasonRequired);

        var expense = await _repository.GetByIdForUpdateAsync(id, cancellationToken);
        if (expense is null)
            return Failure(ExpenseErrors.NotFound);

        if (!TryDecodeVersion(dto.Version, out var requestedVersion))
            return Failure(ExpenseErrors.InvalidVersion);

        if (!expense.RowVersion.SequenceEqual(requestedVersion))
            return Failure(ExpenseErrors.VersionConflict);

        if (expense.Status != ExpenseStatus.Submitted && expense.Status != ExpenseStatus.Draft)
            return Failure(ExpenseErrors.InvalidTransition);

        expense.Status = ExpenseStatus.Rejected;
        // The entity has no dedicated rejection column yet; the reason is kept in Notes.
        expense.Notes = dto.Reason.Trim();
        _repository.SetOriginalRowVersion(expense, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(ExpenseErrors.VersionConflict);
        }

        return Success(expense);
    }

    private async Task<string?> ValidateCategoryAsync(
        Guid categoryId,
        CancellationToken cancellationToken)
    {
        var category = await _categoryRepository.FindAsync(
            category => category.Id == categoryId,
            cancellationToken);

        if (category is null || !category.IsActive)
            return ExpenseErrors.CategoryNotActive;

        return null;
    }

    private async Task<string> GenerateReferenceNumberAsync(
        CancellationToken cancellationToken)
    {
        // Format: EXP-YYYYMMDD-NNN. The collision risk is negligible for a
        // single-company deployment; the unique index guards the remainder.
        var today = DateTime.UtcNow;
        var prefix = $"{ReferencePrefix}-{today:yyyyMMdd}";

        var countToday = await _repository.FindAsync(
            expense => expense.ReferenceNumber.StartsWith(prefix),
            cancellationToken);

        var sequence = countToday is null ? 1 : 2;

        return $"{prefix}-{sequence:D3}";
    }

    private static bool TryDecodeVersion(string? version, out byte[] rowVersion)
    {
        rowVersion = [];
        if (string.IsNullOrWhiteSpace(version))
            return false;

        try
        {
            rowVersion = Convert.FromBase64String(version);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private GenericResult<ExpenseDto> Success(Expense expense) =>
        GenericResult<ExpenseDto>.Success(_mapper.Map<ExpenseDto>(expense));

    private static GenericResult<ExpenseDto> Failure(string error) =>
        GenericResult<ExpenseDto>.Failure(error);

    private static Expression<Func<Expense, bool>> BuildPredicate(
        GetExpensesQueryDto query)
    {
        var status = string.IsNullOrWhiteSpace(query.Status)
            ? null
            : query.Status.Trim();

        var search = string.IsNullOrWhiteSpace(query.Search)
            ? null
            : query.Search.Trim();

        return expense =>
            (!query.CategoryId.HasValue || expense.ExpenseCategoryId == query.CategoryId.Value) &&
            (status == null || expense.Status.ToString() == status) &&
            (!query.ContractId.HasValue || expense.ContractId == query.ContractId.Value) &&
            (!query.AssignmentId.HasValue || expense.AssignmentId == query.AssignmentId.Value) &&
            (!query.EmployeeId.HasValue || expense.EmployeeId == query.EmployeeId.Value) &&
            (!query.From.HasValue || expense.ExpenseDate >= query.From.Value) &&
            (!query.To.HasValue || expense.ExpenseDate <= query.To.Value) &&
            (!query.MinAmount.HasValue || expense.Amount >= query.MinAmount.Value) &&
            (!query.MaxAmount.HasValue || expense.Amount <= query.MaxAmount.Value) &&
            (search == null || expense.Description.Contains(search));
    }

    private static IOrderedQueryable<Expense> ApplySorting(
        IQueryable<Expense> expenses,
        string? sortBy,
        bool descending)
    {
        // Secondary key on Id keeps paging deterministic when values collide.
        return (sortBy?.Trim().ToLowerInvariant(), descending) switch
        {
            ("amount", false) =>
                expenses.OrderBy(expense => expense.Amount)
                    .ThenBy(expense => expense.Id),

            ("amount", true) =>
                expenses.OrderByDescending(expense => expense.Amount)
                    .ThenByDescending(expense => expense.Id),

            ("createdat", false) =>
                expenses.OrderBy(expense => expense.CreatedAt)
                    .ThenBy(expense => expense.Id),

            ("createdat", true) =>
                expenses.OrderByDescending(expense => expense.CreatedAt)
                    .ThenByDescending(expense => expense.Id),

            ("expensedate", false) =>
                expenses.OrderBy(expense => expense.ExpenseDate)
                    .ThenBy(expense => expense.Id),

            _ =>
                expenses.OrderByDescending(expense => expense.ExpenseDate)
                    .ThenByDescending(expense => expense.Id)
        };
    }

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
