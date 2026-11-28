using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Accounting;

namespace ERP.Application.Services.Interfaces.Accounting;

public interface IAccountServices
{
    Task<GenericResult<PaginatedList<AccountDto>>> GetAllAsync(
        GetAccountsQueryDto query,
        CancellationToken cancellationToken = default);

    Task<GenericResult<AccountDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<GenericResult<AccountDto>> CreateAsync(
        CreateAccountDto dto,
        CancellationToken cancellationToken = default);

    Task<GenericResult<AccountDto>> UpdateAsync(
        Guid id,
        UpdateAccountDto dto,
        CancellationToken cancellationToken = default);

    Task<GenericResult<AccountDto>> ActivateAsync(
        Guid id,
        AccountStateChangeDto dto,
        CancellationToken cancellationToken = default);

    Task<GenericResult<AccountDto>> DeactivateAsync(
        Guid id,
        AccountStateChangeDto dto,
        CancellationToken cancellationToken = default);
}
