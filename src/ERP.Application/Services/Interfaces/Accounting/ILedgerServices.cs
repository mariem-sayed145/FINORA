using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Accounting;

namespace ERP.Application.Services.Interfaces.Accounting;

public interface ILedgerServices
{
    /// <summary>E165 - the movements of one account in a period, with running balance.</summary>
    Task<GenericResult<LedgerDto>> GetLedgerAsync(
        Guid accountId,
        GetLedgerQueryDto query,
        CancellationToken cancellationToken = default);

    /// <summary>E166 - the balances of the accounts as of a date.</summary>
    Task<GenericResult<PaginatedList<AccountBalanceDto>>> GetBalancesAsync(
        GetAccountBalancesQueryDto query,
        CancellationToken cancellationToken = default);

    /// <summary>E167 - the balance of one account as of a date.</summary>
    Task<GenericResult<AccountBalanceDto>> GetBalanceAsync(
        Guid accountId,
        GetAccountBalanceQueryDto query,
        CancellationToken cancellationToken = default);
}
