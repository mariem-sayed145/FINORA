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
using Microsoft.EntityFrameworkCore;

namespace ERP.Application.Services.Implementations.Expenses;

/// <summary>
/// Default implementation of <see cref="IExpenseCategoryServices"/>.
/// </summary>
public sealed class ExpenseCategoryServices : IExpenseCategoryServices
{
    private readonly IExpenseCategoryRepository _repository;
    private readonly IMapper _mapper;

    public ExpenseCategoryServices(
        IExpenseCategoryRepository repository,
        IMapper mapper)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    /// <inheritdoc />
    public async Task<PaginatedList<ExpenseCategoryDto>> GetAllAsync(
        GetExpenseCategoriesQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var categories = await _repository.GetAllAsync(
            query.PageNumber,
            query.PageSize,
            BuildPredicate(query),
            items => ApplySorting(items, query.SortBy, query.Descending),
            cancellationToken);

        return new PaginatedList<ExpenseCategoryDto>(
            _mapper.Map<IReadOnlyList<ExpenseCategoryDto>>(categories.Items),
            categories.TotalCount,
            categories.PageNumber,
            categories.PageSize);
    }

    /// <inheritdoc />
    public async Task<GenericResult<ExpenseCategoryDto>> CreateAsync(
        CreateExpenseCategoryDto dto,
        CancellationToken cancellationToken = default)
    {
        var code = NormalizeCode(dto.Code);
        var name = dto.Name.Trim();
        var normalizedName = name.ToUpperInvariant();

        var duplicateError = await FindDuplicateErrorAsync(
            code, normalizedName, null, cancellationToken);
        if (duplicateError is not null)
            return Failure(duplicateError);

        var category = _mapper.Map<ExpenseCategory>(dto);
        category.Code = code;
        category.Name = name;
        category.Description = NormalizeOptionalText(dto.Description);
        category.IsActive = true;
        category.CreatedAt = DateTime.UtcNow;

        try
        {
            await _repository.AddAsync(category, cancellationToken);
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // A concurrent insert may have won the unique index race.
            duplicateError = await FindDuplicateErrorAsync(
                code, normalizedName, null, cancellationToken);
            if (duplicateError is not null)
                return Failure(duplicateError);

            throw;
        }

        return Success(category);
    }

    /// <inheritdoc />
    public async Task<GenericResult<ExpenseCategoryDto>> UpdateAsync(
        Guid id,
        UpdateExpenseCategoryDto dto,
        CancellationToken cancellationToken = default)
    {
        var category = await _repository.GetByIdForUpdateAsync(id, cancellationToken);
        if (category is null)
            return Failure(ExpenseCategoryErrors.NotFound);

        if (!TryDecodeVersion(dto.Version, out var requestedVersion))
            return Failure(ExpenseCategoryErrors.InvalidVersion);

        if (!category.RowVersion.SequenceEqual(requestedVersion))
            return Failure(ExpenseCategoryErrors.VersionConflict);

        var code = NormalizeCode(dto.Code);
        var name = dto.Name.Trim();
        var normalizedName = name.ToUpperInvariant();

        var duplicateError = await FindDuplicateErrorAsync(
            code, normalizedName, id, cancellationToken);
        if (duplicateError is not null)
            return Failure(duplicateError);

        category.Code = code;
        category.Name = name;
        category.Description = NormalizeOptionalText(dto.Description);
        _repository.SetOriginalRowVersion(category, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(ExpenseCategoryErrors.VersionConflict);
        }
        catch (DbUpdateException)
        {
            duplicateError = await FindDuplicateErrorAsync(
                code, normalizedName, id, cancellationToken);
            if (duplicateError is not null)
                return Failure(duplicateError);

            throw;
        }

        return Success(category);
    }

    /// <inheritdoc />
    public Task<GenericResult<ExpenseCategoryDto>> ActivateAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        SetActiveAsync(id, true, cancellationToken);

    /// <inheritdoc />
    public Task<GenericResult<ExpenseCategoryDto>> DeactivateAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        SetActiveAsync(id, false, cancellationToken);

    private async Task<GenericResult<ExpenseCategoryDto>> SetActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var category = await _repository.GetByIdForUpdateAsync(id, cancellationToken);

        if (category is null)
            return Failure(ExpenseCategoryErrors.NotFound);

        // Naturally idempotent: repeating the same status change is a no-op.
        if (category.IsActive == isActive)
            return Success(category);

        category.IsActive = isActive;

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            var current = await _repository.GetByIdAsync(id, cancellationToken);

            if (current is not null && current.IsActive == isActive)
                return Success(current);

            return Failure(ExpenseCategoryErrors.VersionConflict);
        }

        return Success(category);
    }

    private async Task<string?> FindDuplicateErrorAsync(
        string code,
        string normalizedName,
        Guid? excludedId,
        CancellationToken cancellationToken)
    {
        if (await _repository.FindAsync(
                category => category.Id != excludedId &&
                            category.Code.ToUpper() == code,
                cancellationToken) is not null)
            return ExpenseCategoryErrors.DuplicateCode;

        if (await _repository.FindAsync(
                category => category.Id != excludedId &&
                            category.Name.ToUpper() == normalizedName,
                cancellationToken) is not null)
            return ExpenseCategoryErrors.DuplicateName;

        return null;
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

    private GenericResult<ExpenseCategoryDto> Success(ExpenseCategory category) =>
        GenericResult<ExpenseCategoryDto>.Success(_mapper.Map<ExpenseCategoryDto>(category));

    private static GenericResult<ExpenseCategoryDto> Failure(string error) =>
        GenericResult<ExpenseCategoryDto>.Failure(error);

    private static Expression<Func<ExpenseCategory, bool>> BuildPredicate(
        GetExpenseCategoriesQueryDto query)
    {
        var status = string.IsNullOrWhiteSpace(query.Status)
            ? null
            : query.Status.Trim().ToLowerInvariant();

        var search = string.IsNullOrWhiteSpace(query.Search)
            ? null
            : query.Search.Trim();

        return category =>
            (status == null ||
             (status == "active" && category.IsActive) ||
             (status == "inactive" && !category.IsActive)) &&
            (search == null ||
             category.Name.Contains(search) ||
             category.Code.Contains(search));
    }

    private static IOrderedQueryable<ExpenseCategory> ApplySorting(
        IQueryable<ExpenseCategory> categories,
        string? sortBy,
        bool descending)
    {
        // Secondary key on Id keeps paging deterministic when names collide.
        return (sortBy?.Trim().ToLowerInvariant(), descending) switch
        {
            ("code", false) =>
                categories.OrderBy(category => category.Code)
                    .ThenBy(category => category.Id),

            ("code", true) =>
                categories.OrderByDescending(category => category.Code)
                    .ThenByDescending(category => category.Id),

            ("name", true) =>
                categories.OrderByDescending(category => category.Name)
                    .ThenByDescending(category => category.Id),

            _ =>
                categories.OrderBy(category => category.Name)
                    .ThenBy(category => category.Id)
        };
    }

    private static string NormalizeCode(string value) =>
        value.Trim().ToUpperInvariant();

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
