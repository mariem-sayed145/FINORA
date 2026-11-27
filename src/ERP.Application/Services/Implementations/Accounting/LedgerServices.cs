using ERP.Application.Common;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Accounting;
using ERP.Application.Repositories.Accounting;
using ERP.Application.Services.Interfaces.Accounting;

namespace ERP.Application.Services.Implementations.Accounting;

/// <summary>The general ledger, account balances (E165, E166, E167). Balances are debit minus credit.</summary>
public class LedgerServices : ILedgerServices
{
    private readonly ILedgerRepository _ledger;
    private readonly TimeProvider _clock;

    public LedgerServices(ILedgerRepository ledger, TimeProvider clock)
    {
        _ledger = ledger;
        _clock = clock;
    }

    // ---- E165 ----

    public async Task<GenericResult<LedgerDto>> GetLedgerAsync(
        Guid accountId,
        GetLedgerQueryDto query,
        CancellationToken cancellationToken = default)
    {
        if (query.Page < 1 || query.PageSize < 1 || query.PageSize > GetLedgerQueryDto.MaximumPageSize)
            return GenericResult<LedgerDto>.Failure(LedgerErrors.InvalidPaging);

        if (query.From is not { } from || query.To is not { } to)
            return GenericResult<LedgerDto>.Failure(LedgerErrors.PeriodRequired);

        if (from > to)
            return GenericResult<LedgerDto>.Failure(LedgerErrors.InvalidPeriod);

        string? sourceType = null;
        if (!string.IsNullOrWhiteSpace(query.SourceType))
        {
            if (!JournalSourceTypes.TryNormalize(query.SourceType, out var normalized))
                return GenericResult<LedgerDto>.Failure(LedgerErrors.InvalidSourceType);
            sourceType = normalized;
        }

        var direction = query.SortDirection?.Trim().ToLowerInvariant() ?? "asc";
        if (direction is not ("asc" or "desc"))
            return GenericResult<LedgerDto>.Failure(LedgerErrors.InvalidSort);

        var account = await _ledger.GetAccountAsync(accountId, cancellationToken);
        if (account is null)
            return GenericResult<LedgerDto>.Failure(LedgerErrors.AccountNotFound);

        var opening = await _ledger.GetNetBeforeAsync(accountId, from, cancellationToken);
        var rows = await _ledger.GetLinesAsync(accountId, from, to, cancellationToken);

        // The running balance counts every line of the account, so a filter or a page never changes it.
        var running = opening;
        var lines = new List<LedgerLineDto>(rows.Count);
        foreach (var row in rows)
        {
            running += row.Debit - row.Credit;
            lines.Add(new LedgerLineDto
            {
                JournalEntryId = row.JournalEntryId,
                EntryNumber = row.EntryNumber,
                EntryDate = row.EntryDate,
                Debit = row.Debit,
                Credit = row.Credit,
                RunningBalance = running,
                Description = row.Description,
                SourceType = row.SourceType,
                SourceId = row.SourceId
            });
        }

        var totalDebit = rows.Sum(row => row.Debit);
        var totalCredit = rows.Sum(row => row.Credit);

        IEnumerable<LedgerLineDto> shown = sourceType is null
            ? lines
            : lines.Where(line => line.SourceType == sourceType);

        var matching = shown.ToList();
        if (direction == "desc")
            matching.Reverse();

        var pageItems = matching
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        return GenericResult<LedgerDto>.Success(new LedgerDto
        {
            AccountId = account.Id,
            AccountCode = account.Code,
            AccountName = account.Name,
            From = from,
            To = to,
            OpeningBalance = opening,
            TotalDebit = totalDebit,
            TotalCredit = totalCredit,
            ClosingBalance = opening + totalDebit - totalCredit,
            Lines = pageItems,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = matching.Count,
            TotalPages = (int)Math.Ceiling(matching.Count / (double)query.PageSize)
        });
    }

    // ---- E166 ----

    public async Task<GenericResult<PaginatedList<AccountBalanceDto>>> GetBalancesAsync(
        GetAccountBalancesQueryDto query,
        CancellationToken cancellationToken = default)
    {
        if (query.Page < 1 || query.PageSize < 1 || query.PageSize > GetAccountBalancesQueryDto.MaximumPageSize)
            return ListFailure(LedgerErrors.InvalidPaging);

        var sortBy = query.SortBy?.Trim().ToLowerInvariant() ?? "code";
        if (sortBy is not ("code" or "balance"))
            return ListFailure(LedgerErrors.InvalidSort);

        var direction = query.SortDirection?.Trim().ToLowerInvariant() ?? (sortBy == "balance" ? "desc" : "asc");
        if (direction is not ("asc" or "desc"))
            return ListFailure(LedgerErrors.InvalidSort);

        string? type = null;
        if (!string.IsNullOrWhiteSpace(query.Type))
        {
            if (!AccountTypes.TryNormalize(query.Type, out var normalized))
                return ListFailure(LedgerErrors.InvalidAccountType);
            type = normalized;
        }

        var asOf = query.AsOfDate ?? Today();
        var rows = await _ledger.GetBalancesAsync(asOf, type, query.IsActive, cancellationToken);

        var balances = rows
            .Select(row => ToDto(row, asOf))
            .Where(balance => query.IncludeZeroBalances || balance.DebitTotal != balance.CreditTotal)
            .ToList();

        var ordered = (sortBy, direction) switch
        {
            ("balance", "desc") => balances.OrderByDescending(b => b.Balance).ThenBy(b => b.Code, StringComparer.Ordinal),
            ("balance", _) => balances.OrderBy(b => b.Balance).ThenBy(b => b.Code, StringComparer.Ordinal),
            (_, "desc") => balances.OrderByDescending(b => b.Code, StringComparer.Ordinal),
            _ => balances.OrderBy(b => b.Code, StringComparer.Ordinal)
        };

        var pageItems = ordered
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        return GenericResult<PaginatedList<AccountBalanceDto>>.Success(
            new PaginatedList<AccountBalanceDto>(pageItems, balances.Count, query.Page, query.PageSize));
    }

    // ---- E167 ----

    public async Task<GenericResult<AccountBalanceDto>> GetBalanceAsync(
        Guid accountId,
        GetAccountBalanceQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var asOf = query.AsOfDate ?? Today();

        var row = await _ledger.GetBalanceAsync(accountId, asOf, cancellationToken);
        return row is null
            ? GenericResult<AccountBalanceDto>.Failure(LedgerErrors.AccountNotFound)
            : GenericResult<AccountBalanceDto>.Success(ToDto(row, asOf));
    }

    // ---- helpers ----

    private DateOnly Today() => DateOnly.FromDateTime(_clock.GetUtcNow().UtcDateTime);

    private static AccountBalanceDto ToDto(AccountBalanceRow row, DateOnly asOf)
    {
        var net = row.Debit - row.Credit;

        // With no balance the account shows the side it normally sits on: assets and expenses are debit accounts.
        var side = net > 0m ? "Debit"
            : net < 0m ? "Credit"
            : row.Type is AccountTypes.Asset or AccountTypes.Expense ? "Debit" : "Credit";

        return new AccountBalanceDto
        {
            AccountId = row.AccountId,
            Code = row.Code,
            Name = row.Name,
            Type = row.Type,
            DebitTotal = row.Debit,
            CreditTotal = row.Credit,
            Balance = Math.Abs(net),
            BalanceSide = side,
            AsOfDate = asOf
        };
    }

    private static GenericResult<PaginatedList<AccountBalanceDto>> ListFailure(string error) =>
        GenericResult<PaginatedList<AccountBalanceDto>>.Failure(error);
}
