using System.Linq.Expressions;
using AutoMapper;
using ERP.Application.Common;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Exceptions;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Accounting;
using ERP.Application.Repositories.Accounting;
using ERP.Application.Services.Interfaces.Accounting;
using ERP.Domain.Entities.Accounting;
using Microsoft.EntityFrameworkCore;

namespace ERP.Application.Services.Implementations.Accounting;

/// <summary>Chart of accounts (E146 to E151).</summary>
public class AccountServices : IAccountServices
{
    private static readonly string[] SortFields = ["code", "name", "type"];

    private readonly IAccountRepository _repository;
    private readonly IMapper _mapper;

    public AccountServices(IAccountRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<GenericResult<PaginatedList<AccountDto>>> GetAllAsync(
        GetAccountsQueryDto query,
        CancellationToken cancellationToken = default)
    {
        if (query.Page < 1 || query.PageSize < 1 || query.PageSize > GetAccountsQueryDto.MaximumPageSize)
            return GenericResult<PaginatedList<AccountDto>>.Failure(AccountErrors.InvalidPaging);

        var sortBy = query.SortBy?.Trim().ToLowerInvariant() ?? "code";
        var direction = query.SortDirection?.Trim().ToLowerInvariant() ?? "asc";
        if (!SortFields.Contains(sortBy) || direction is not ("asc" or "desc"))
            return GenericResult<PaginatedList<AccountDto>>.Failure(AccountErrors.InvalidSort);

        string? type = null;
        if (!string.IsNullOrWhiteSpace(query.Type))
        {
            if (!AccountTypes.TryNormalize(query.Type, out var normalized))
                return GenericResult<PaginatedList<AccountDto>>.Failure(AccountErrors.InvalidType);
            type = normalized;
        }

        var accounts = await _repository.GetAllAsync(
            query.Page,
            query.PageSize,
            BuildPredicate(query, type),
            items => ApplySorting(items, sortBy, direction == "desc"),
            cancellationToken);

        var page = new PaginatedList<AccountDto>(
            _mapper.Map<IReadOnlyList<AccountDto>>(accounts.Items),
            accounts.TotalCount,
            accounts.PageNumber,
            accounts.PageSize);

        return GenericResult<PaginatedList<AccountDto>>.Success(page);
    }

    public async Task<GenericResult<AccountDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var account = await _repository.GetByIdAsync(id, cancellationToken);
        return account is null ? Failure(AccountErrors.NotFound) : Success(account);
    }

    public async Task<GenericResult<AccountDto>> CreateAsync(
        CreateAccountDto dto,
        CancellationToken cancellationToken = default)
    {
        if (!AccountTypes.TryNormalize(dto.Type, out var type))
            return Failure(AccountErrors.InvalidType);

        var code = dto.Code.Trim().ToUpperInvariant();
        var name = dto.Name.Trim();

        if (dto.ParentId is { } parentId &&
            await _repository.GetByIdAsync(parentId, cancellationToken) is null)
            return Failure(AccountErrors.ParentNotFound);

        if (await CodeExistsAsync(code, null, cancellationToken))
            return Failure(AccountErrors.DuplicateCode);

        var account = new Account
        {
            Code = code,
            Name = name,
            AccountType = type,
            Description = NormalizeOptionalText(dto.Description),
            ParentAccountId = dto.ParentId,
            IsActive = true
        };

        try
        {
            await _repository.AddAsync(account, cancellationToken);
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Two requests can pass the check together. The unique index decides, so report it as a duplicate.
            if (await CodeExistsAsync(code, null, cancellationToken))
                return Failure(AccountErrors.DuplicateCode);

            throw;
        }

        return Success(account);
    }

    public async Task<GenericResult<AccountDto>> UpdateAsync(
        Guid id,
        UpdateAccountDto dto,
        CancellationToken cancellationToken = default)
    {
        var account = await _repository.GetByIdForUpdateAsync(id, cancellationToken);
        if (account is null)
            return Failure(AccountErrors.NotFound);

        if (!TryDecodeVersion(dto.Version, out var requestedVersion))
            return Failure(AccountErrors.InvalidVersion);
        if (!account.RowVersion.SequenceEqual(requestedVersion))
            return Failure(AccountErrors.VersionConflict);

        // Code and type: optional, and frozen once the account has posted lines.
        var code = string.IsNullOrWhiteSpace(dto.Code) ? account.Code : dto.Code.Trim().ToUpperInvariant();
        var type = account.AccountType;
        if (!string.IsNullOrWhiteSpace(dto.Type) && !AccountTypes.TryNormalize(dto.Type, out type))
            return Failure(AccountErrors.InvalidType);

        var codeChanged = !string.Equals(code, account.Code, StringComparison.OrdinalIgnoreCase);
        var typeChanged = !string.Equals(type, account.AccountType, StringComparison.Ordinal);
        if ((codeChanged || typeChanged) && await _repository.HasPostedLinesAsync(id, cancellationToken))
            return Failure(AccountErrors.HasPostedLines);

        if (codeChanged && await CodeExistsAsync(code, id, cancellationToken))
            return Failure(AccountErrors.DuplicateCode);

        if (dto.ParentId is { } parentId)
        {
            if (await _repository.GetByIdAsync(parentId, cancellationToken) is null)
                return Failure(AccountErrors.ParentNotFound);

            if (await _repository.WouldCreateCycleAsync(id, parentId, cancellationToken))
                return Failure(AccountErrors.ParentCycle);
        }

        account.Code = code;
        account.AccountType = type;
        account.Name = dto.Name.Trim();
        account.Description = NormalizeOptionalText(dto.Description);
        account.ParentAccountId = dto.ParentId;
        _repository.SetOriginalRowVersion(account, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(AccountErrors.VersionConflict);
        }
        catch (DbUpdateException)
        {
            if (codeChanged && await CodeExistsAsync(code, id, cancellationToken))
                return Failure(AccountErrors.DuplicateCode);

            throw;
        }

        return Success(account);
    }

    public Task<GenericResult<AccountDto>> ActivateAsync(
        Guid id,
        AccountStateChangeDto dto,
        CancellationToken cancellationToken = default) =>
        SetActiveAsync(id, dto, true, cancellationToken);

    public Task<GenericResult<AccountDto>> DeactivateAsync(
        Guid id,
        AccountStateChangeDto dto,
        CancellationToken cancellationToken = default) =>
        SetActiveAsync(id, dto, false, cancellationToken);

    private async Task<GenericResult<AccountDto>> SetActiveAsync(
        Guid id,
        AccountStateChangeDto dto,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var account = await _repository.GetByIdForUpdateAsync(id, cancellationToken);
        if (account is null)
            return Failure(AccountErrors.NotFound);

        if (!TryDecodeVersion(dto.Version, out var requestedVersion))
            return Failure(AccountErrors.InvalidVersion);
        if (!account.RowVersion.SequenceEqual(requestedVersion))
            return Failure(AccountErrors.VersionConflict);

        // Already in the requested state: nothing to change, so repeating the call is harmless.
        if (account.IsActive == isActive)
            return Success(account);

        // An account that Draft entries still use cannot be switched off (spec E151).
        if (!isActive && await _repository.HasDraftLinesAsync(id, cancellationToken))
            return Failure(AccountErrors.InUse);

        account.IsActive = isActive;
        _repository.SetOriginalRowVersion(account, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(AccountErrors.VersionConflict);
        }

        return Success(account);
    }

    private async Task<bool> CodeExistsAsync(string code, Guid? excludedId, CancellationToken cancellationToken) =>
        await _repository.FindAsync(
            account => account.Id != excludedId && account.Code == code,
            cancellationToken) is not null;

    private static Expression<Func<Account, bool>> BuildPredicate(GetAccountsQueryDto query, string? type)
    {
        var isActive = query.IsActive;
        var parentId = query.ParentId;
        var search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();

        return account =>
            (type == null || account.AccountType == type) &&
            (isActive == null || account.IsActive == isActive) &&
            (parentId == null || account.ParentAccountId == parentId) &&
            (search == null || account.Code.Contains(search) || account.Name.Contains(search));
    }

    private static IOrderedQueryable<Account> ApplySorting(
        IQueryable<Account> accounts,
        string sortBy,
        bool descending) =>
        (sortBy, descending) switch
        {
            ("name", false) => accounts.OrderBy(a => a.Name).ThenBy(a => a.Id),
            ("name", true) => accounts.OrderByDescending(a => a.Name).ThenByDescending(a => a.Id),
            ("type", false) => accounts.OrderBy(a => a.AccountType).ThenBy(a => a.Code),
            ("type", true) => accounts.OrderByDescending(a => a.AccountType).ThenByDescending(a => a.Code),
            (_, true) => accounts.OrderByDescending(a => a.Code).ThenByDescending(a => a.Id),
            _ => accounts.OrderBy(a => a.Code).ThenBy(a => a.Id)
        };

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

    private GenericResult<AccountDto> Success(Account account) =>
        GenericResult<AccountDto>.Success(_mapper.Map<AccountDto>(account));

    private static GenericResult<AccountDto> Failure(string error) =>
        GenericResult<AccountDto>.Failure(error);

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
