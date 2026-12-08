using ERP.Application.Abstractions.Identity;
using ERP.Application.Common;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Accounting;
using ERP.Application.DTOs.Reports;
using ERP.Application.Repositories.Dashboards;
using ERP.Application.Repositories.Reports;
using ERP.Application.Services.Interfaces.Reports;
using ERP.Domain.Enums;

namespace ERP.Application.Services.Implementations.Reports;

public class ReportServices : IReportServices
{
    private const int MaximumPeriodDays = 366 * 5;
    private const string UnassignedKey = "unassigned";
    private const string UnassignedLabel = "Unassigned";
    private const int DefaultPageSize = 20;
    private const int MaximumPageSize = 100;
    private const string InvoiceSourceType = "Invoice";
    private const string ExpenseSourceType = "Expense";

    private readonly IReportRepository _reports;
    private readonly IDashboardRepository _dashboard;
    private readonly TimeProvider _timeProvider;
    private readonly ICurrentUser? _currentUser;

    public ReportServices(
        IReportRepository reports,
        IDashboardRepository dashboard,
        TimeProvider timeProvider,
        ICurrentUser? currentUser = null)
    {
        _reports = reports;
        _dashboard = dashboard;
        _timeProvider = timeProvider;
        _currentUser = currentUser;
    }

    private enum RevenueGroupBy { Client, Service, Contract, Month }

    private enum ExpenseGroupBy { Category, Context, Month }

    private enum CashFlowGroupBy { Month, Week }

    private enum ReceivableSort { DueDate, RemainingBalance, DaysOverdue }

    // ---------------------------------------------------------------- E170

    public async Task<GenericResult<RevenueReportDto>> GetRevenueReportAsync(
        GetRevenueReportQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var (from, to, periodError) = ResolvePeriod(query.From, query.To, DateOnly.FromDateTime(nowUtc), required: true);
        if (periodError is not null)
            return GenericResult<RevenueReportDto>.Failure(periodError);

        if (!TryParseOptionalGroupBy<RevenueGroupBy>(query.GroupBy, out var groupBy))
            return GenericResult<RevenueReportDto>.Failure(ReportErrors.InvalidGroupBy);

        var rows = await _reports.GetLedgerSourceTotalsAsync(from, to, LedgerRules.RevenueAccountType, cancellationToken);

        var needsClientOrContract = query.ClientId is not null || query.ContractId is not null ||
                                    groupBy is RevenueGroupBy.Client or RevenueGroupBy.Contract;
        var needsService = query.ServiceId is not null || groupBy is RevenueGroupBy.Service;

        var attributions = new Dictionary<Guid, InvoiceAttribution>();
        var shares = Enumerable.Empty<InvoiceServiceShare>().ToLookup(share => share.InvoiceId);

        if (needsClientOrContract || needsService)
        {
            var invoiceIds = rows
                .Where(row => row.SourceType == InvoiceSourceType && row.SourceId is not null)
                .Select(row => row.SourceId!.Value)
                .Distinct()
                .ToList();

            if (invoiceIds.Count > 0)
            {
                attributions = (await _reports.GetInvoiceAttributionsAsync(invoiceIds, cancellationToken))
                    .ToDictionary(item => item.InvoiceId);

                if (needsService)
                    shares = (await _reports.GetInvoiceServiceSharesAsync(invoiceIds, cancellationToken))
                        .ToLookup(share => share.InvoiceId);
            }
        }

        var slices = new List<RevenueSlice>();
        foreach (var row in rows)
        {
            var amount = row.Credit - row.Debit;
            if (amount == 0m)
                continue;

            InvoiceAttribution? attribution = null;
            if (row.SourceType == InvoiceSourceType && row.SourceId is { } invoiceId)
                attributions.TryGetValue(invoiceId, out attribution);

            var invoiceShares = attribution is null
                ? []
                : shares[attribution.InvoiceId].ToList();

            var shareTotal = invoiceShares.Sum(share => share.Amount);

            if (!needsService || invoiceShares.Count == 0 || shareTotal <= 0m)
            {
                slices.Add(new RevenueSlice(row.Year, row.Month, attribution, null, null, amount));
                continue;
            }

            // The invoice revenue is split by line amount; the last part takes the rounding remainder.
            var allocated = 0m;
            for (var index = 0; index < invoiceShares.Count; index++)
            {
                var share = invoiceShares[index];
                var portion = index == invoiceShares.Count - 1
                    ? amount - allocated
                    : Math.Round(amount * share.Amount / shareTotal, 2);
                allocated += portion;

                slices.Add(new RevenueSlice(row.Year, row.Month, attribution, share.ServiceId, share.ServiceName, portion));
            }
        }

        var filtered = slices
            .Where(slice => query.ClientId is null || slice.Attribution?.ClientId == query.ClientId)
            .Where(slice => query.ContractId is null || slice.Attribution?.ContractId == query.ContractId)
            .Where(slice => query.ServiceId is null || slice.ServiceId == query.ServiceId)
            .ToList();

        var breakdown = groupBy switch
        {
            RevenueGroupBy.Client => Summarize(filtered.Select(slice => (
                slice.Attribution is null ? UnassignedKey : slice.Attribution.ClientId.ToString(),
                slice.Attribution?.ClientName ?? UnassignedLabel,
                slice.Amount)), orderByKey: false),
            RevenueGroupBy.Contract => Summarize(filtered.Select(slice => (
                slice.Attribution?.ContractId?.ToString() ?? UnassignedKey,
                slice.Attribution?.ContractNumber ?? UnassignedLabel,
                slice.Amount)), orderByKey: false),
            RevenueGroupBy.Service => Summarize(filtered.Select(slice => (
                slice.ServiceId?.ToString() ?? UnassignedKey,
                slice.ServiceName ?? UnassignedLabel,
                slice.Amount)), orderByKey: false),
            RevenueGroupBy.Month => Summarize(filtered.Select(slice => (
                MonthKey(slice.Year, slice.Month),
                MonthKey(slice.Year, slice.Month),
                slice.Amount)), orderByKey: true),
            _ => []
        };

        var report = new RevenueReportDto
        {
            From = from,
            To = to,
            TotalRevenue = filtered.Sum(slice => slice.Amount),
            Breakdown = breakdown,
            Meta = BuildMeta("Revenue", nowUtc, new Dictionary<string, object?>
            {
                ["from"] = from,
                ["to"] = to,
                ["clientId"] = query.ClientId,
                ["serviceId"] = query.ServiceId,
                ["contractId"] = query.ContractId,
                ["groupBy"] = groupBy?.ToString()
            })
        };

        return GenericResult<RevenueReportDto>.Success(report);
    }

    // ---------------------------------------------------------------- E171

    public async Task<GenericResult<ExpenseReportDto>> GetExpenseReportAsync(
        GetExpenseReportQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var (from, to, periodError) = ResolvePeriod(query.From, query.To, DateOnly.FromDateTime(nowUtc), required: true);
        if (periodError is not null)
            return GenericResult<ExpenseReportDto>.Failure(periodError);

        if (!TryParseOptionalGroupBy<ExpenseGroupBy>(query.GroupBy, out var groupBy))
            return GenericResult<ExpenseReportDto>.Failure(ReportErrors.InvalidGroupBy);

        var rows = await _reports.GetLedgerSourceTotalsAsync(from, to, LedgerRules.ExpenseAccountType, cancellationToken);

        var hasFilter = query.CategoryId is not null || query.ContractId is not null ||
                        query.AssignmentId is not null || query.DepartmentId is not null;
        var needsAttribution = hasFilter || groupBy is ExpenseGroupBy.Category or ExpenseGroupBy.Context;

        var attributions = new Dictionary<Guid, ExpenseAttribution>();
        if (needsAttribution)
        {
            var expenseIds = rows
                .Where(row => row.SourceType == ExpenseSourceType && row.SourceId is not null)
                .Select(row => row.SourceId!.Value)
                .Distinct()
                .ToList();

            if (expenseIds.Count > 0)
                attributions = (await _reports.GetExpenseAttributionsAsync(expenseIds, cancellationToken))
                    .ToDictionary(item => item.ExpenseId);
        }

        var slices = new List<ExpenseSlice>();
        foreach (var row in rows)
        {
            var amount = row.Debit - row.Credit;
            if (amount == 0m)
                continue;

            ExpenseAttribution? attribution = null;
            if (row.SourceType == ExpenseSourceType && row.SourceId is { } expenseId)
                attributions.TryGetValue(expenseId, out attribution);

            slices.Add(new ExpenseSlice(row.Year, row.Month, attribution, amount));
        }

        // Entries that are not linked to an expense record (manual entries) cannot match a filter.
        var filtered = slices
            .Where(slice => query.CategoryId is null || slice.Attribution?.CategoryId == query.CategoryId)
            .Where(slice => query.ContractId is null || slice.Attribution?.ContractId == query.ContractId)
            .Where(slice => query.AssignmentId is null || slice.Attribution?.AssignmentId == query.AssignmentId)
            .Where(slice => query.DepartmentId is null || slice.Attribution?.DepartmentId == query.DepartmentId)
            .ToList();

        var breakdown = groupBy switch
        {
            ExpenseGroupBy.Category => Summarize(filtered.Select(slice => (
                slice.Attribution is null ? UnassignedKey : slice.Attribution.CategoryId.ToString(),
                slice.Attribution?.CategoryName ?? UnassignedLabel,
                slice.Amount)), orderByKey: false),
            ExpenseGroupBy.Context => Summarize(filtered.Select(slice => ContextOf(slice)), orderByKey: false),
            ExpenseGroupBy.Month => Summarize(filtered.Select(slice => (
                MonthKey(slice.Year, slice.Month),
                MonthKey(slice.Year, slice.Month),
                slice.Amount)), orderByKey: true),
            _ => []
        };

        var report = new ExpenseReportDto
        {
            From = from,
            To = to,
            TotalExpenses = filtered.Sum(slice => slice.Amount),
            Breakdown = breakdown,
            Meta = BuildMeta("Expenses", nowUtc, new Dictionary<string, object?>
            {
                ["from"] = from,
                ["to"] = to,
                ["categoryId"] = query.CategoryId,
                ["contractId"] = query.ContractId,
                ["assignmentId"] = query.AssignmentId,
                ["departmentId"] = query.DepartmentId,
                ["groupBy"] = groupBy?.ToString()
            })
        };

        return GenericResult<ExpenseReportDto>.Success(report);
    }

    // ---------------------------------------------------------------- E173

    public async Task<GenericResult<AccountsReceivableDto>> GetAccountsReceivableAsync(
        GetAccountsReceivableQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var asOf = query.AsOfDate ?? DateOnly.FromDateTime(nowUtc);

        var page = query.Page ?? 1;
        var pageSize = query.PageSize ?? DefaultPageSize;
        if (page < 1 || pageSize < 1 || pageSize > MaximumPageSize)
            return GenericResult<AccountsReceivableDto>.Failure(ReportErrors.InvalidPaging);

        if (!TryParseOptionalGroupBy<ReceivableSort>(query.SortBy, out var requestedSort))
            return GenericResult<AccountsReceivableDto>.Failure(ReportErrors.InvalidSort);

        var sort = requestedSort ?? ReceivableSort.DueDate;

        var rows = await _reports.GetOpenInvoicesAsync(asOf, query.ClientId, cancellationToken);

        var invoices = rows
            .Select(row => new ReceivableInvoiceDto
            {
                InvoiceId = row.InvoiceId,
                InvoiceNumber = row.InvoiceNumber,
                ClientId = row.ClientId,
                ClientName = row.ClientName,
                IssueDate = row.IssueDate,
                DueDate = row.DueDate,
                TotalAmount = row.TotalAmount,
                PaidAmount = row.PaidAmount,
                RemainingBalance = row.TotalAmount - row.PaidAmount,
                DaysOverdue = Math.Max(0, asOf.DayNumber - row.DueDate.DayNumber)
            })
            .ToList();

        // Totals and buckets cover every open invoice, not only the requested page.
        var totalOutstanding = invoices.Sum(invoice => invoice.RemainingBalance);
        var totalOverdue = invoices.Where(invoice => invoice.DaysOverdue > 0).Sum(invoice => invoice.RemainingBalance);

        var buckets = new List<AgingBucketDto>
        {
            Bucket("Current", invoices.Where(invoice => invoice.DaysOverdue == 0)),
            Bucket("1-30", invoices.Where(invoice => invoice.DaysOverdue is >= 1 and <= 30)),
            Bucket("31-60", invoices.Where(invoice => invoice.DaysOverdue is >= 31 and <= 60)),
            Bucket("61-90", invoices.Where(invoice => invoice.DaysOverdue is >= 61 and <= 90)),
            Bucket("90+", invoices.Where(invoice => invoice.DaysOverdue > 90))
        };

        var sorted = sort switch
        {
            ReceivableSort.RemainingBalance => invoices
                .OrderByDescending(invoice => invoice.RemainingBalance)
                .ThenBy(invoice => invoice.InvoiceNumber, StringComparer.Ordinal),
            ReceivableSort.DaysOverdue => invoices
                .OrderByDescending(invoice => invoice.DaysOverdue)
                .ThenBy(invoice => invoice.InvoiceNumber, StringComparer.Ordinal),
            _ => invoices
                .OrderBy(invoice => invoice.DueDate)
                .ThenBy(invoice => invoice.InvoiceNumber, StringComparer.Ordinal)
        };

        var pageItems = sorted
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        // The report must reconcile with the receivable ledger (SRS-FR-063). A client filter covers only
        // part of the ledger, so the comparison is skipped then.
        decimal? ledgerBalance = null;
        decimal? difference = null;
        bool? isReconciled = null;

        if (query.ClientId is null)
        {
            ledgerBalance = await _reports.GetAccountBalanceAsync(LedgerRules.ReceivableAccountCode, asOf, cancellationToken);
            difference = totalOutstanding - ledgerBalance;
            isReconciled = difference == 0m;
        }

        var report = new AccountsReceivableDto
        {
            AsOfDate = asOf,
            TotalOutstanding = totalOutstanding,
            TotalOverdue = totalOverdue,
            AgingBuckets = buckets,
            Invoices = pageItems,
            Page = page,
            PageSize = pageSize,
            TotalCount = invoices.Count,
            TotalPages = (int)Math.Ceiling(invoices.Count / (double)pageSize),
            ReceivableLedgerBalance = ledgerBalance,
            ReconciliationDifference = difference,
            IsReconciled = isReconciled,
            Meta = BuildMeta("AccountsReceivable", nowUtc, new Dictionary<string, object?>
            {
                ["asOfDate"] = asOf,
                ["clientId"] = query.ClientId,
                ["page"] = page,
                ["pageSize"] = pageSize,
                ["sortBy"] = sort.ToString()
            })
        };

        return GenericResult<AccountsReceivableDto>.Success(report);
    }

    // ---------------------------------------------------------------- E178

    public async Task<GenericResult<OperationalKpisReportDto>> GetOperationalKpisAsync(
        GetOperationalKpisQueryDto query,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser is not { IsAuthenticated: true })
            return GenericResult<OperationalKpisReportDto>.Failure(ReportErrors.Forbidden);

        var isOversight =
            _currentUser.IsInRole(RoleConstants.Admin) ||
            _currentUser.IsInRole(RoleConstants.Management);

        Guid? effectiveManagerId;
        if (isOversight)
        {
            effectiveManagerId = query.ManagerId;
        }
        else
        {
            if (!_currentUser.IsInRole(RoleConstants.Manager) || !_currentUser.EmployeeId.HasValue)
                return GenericResult<OperationalKpisReportDto>.Failure(ReportErrors.Forbidden);

            if (query.ManagerId.HasValue && query.ManagerId.Value != _currentUser.EmployeeId.Value)
                return GenericResult<OperationalKpisReportDto>.Failure(ReportErrors.Forbidden);

            effectiveManagerId = _currentUser.EmployeeId.Value;
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var (from, to, periodError) = ResolvePeriod(query.From, query.To, DateOnly.FromDateTime(nowUtc), required: false);
        if (periodError is not null)
            return GenericResult<OperationalKpisReportDto>.Failure(periodError);

        if (effectiveManagerId is { } managerId && !await _dashboard.EmployeeExistsAsync(managerId, cancellationToken))
            return GenericResult<OperationalKpisReportDto>.Failure(ReportErrors.EmployeeNotFound);

        // Only verify global employee existence for oversight roles to avoid cross-team ID existence oracles for managers.
        if (isOversight && query.EmployeeId is { } employeeId && !await _dashboard.EmployeeExistsAsync(employeeId, cancellationToken))
            return GenericResult<OperationalKpisReportDto>.Failure(ReportErrors.EmployeeNotFound);

        // Company-wide figures come from the very same query as the management dashboard (AC-17).
        var snapshot = effectiveManagerId is null && query.EmployeeId is null
            ? await _dashboard.GetOperationalSnapshotAsync(from, to, nowUtc, cancellationToken)
            : await _reports.GetOperationalSnapshotAsync(from, to, nowUtc, effectiveManagerId, query.EmployeeId, cancellationToken);

        var workload = await _reports.GetWorkloadAsync(effectiveManagerId, query.EmployeeId, nowUtc, cancellationToken);

        var completionRate = ToPercentage(snapshot.CompletedTasksDueInPeriod, snapshot.TasksDueInPeriod);
        var onTimeRate = ToPercentage(snapshot.CompletedOnTimeTasksDueInPeriod, snapshot.CompletedTasksDueInPeriod);

        var unavailable = new List<string>();
        if (completionRate is null)
            unavailable.Add("taskCompletionRate");

        if (onTimeRate is null)
            unavailable.Add("onTimeDeliveryRate");

        var report = new OperationalKpisReportDto
        {
            ActiveAssignments = snapshot.ActiveAssignments,
            TaskCompletionRate = completionRate,
            OnTimeDeliveryRate = onTimeRate,
            OverdueTasks = snapshot.OverdueTasks,
            Workload = workload
                .Select(row => new ReportWorkloadItemDto
                {
                    EmployeeId = row.EmployeeId,
                    Name = row.Name,
                    OpenTasks = row.OpenTasks,
                    OverdueTasks = row.OverdueTasks
                })
                .ToList(),
            Unavailable = unavailable,
            Meta = BuildMeta("OperationalKpis", nowUtc, new Dictionary<string, object?>
            {
                ["from"] = from,
                ["to"] = to,
                ["managerId"] = effectiveManagerId,
                ["employeeId"] = query.EmployeeId
            })
        };

        return GenericResult<OperationalKpisReportDto>.Success(report);
    }

    // ---------------------------------------------------------------- E172

    public async Task<GenericResult<ProfitAndLossDto>> GetProfitAndLossAsync(
        GetProfitAndLossQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var (from, to, periodError) = ResolvePeriod(query.From, query.To, DateOnly.FromDateTime(nowUtc), required: true);
        if (periodError is not null)
            return GenericResult<ProfitAndLossDto>.Failure(periodError);

        var accounts = await _reports.GetAccountTotalsAsync(from, to, accountType: null, cancellationToken);

        // Revenue is credit-normal, expenses are debit-normal. Accounts that net to zero are left out.
        var revenueLines = accounts
            .Where(account => account.Type == LedgerRules.RevenueAccountType)
            .Select(account => ToLine(account, account.Credit - account.Debit))
            .Where(line => line.Amount != 0m)
            .OrderBy(line => line.Code, StringComparer.Ordinal)
            .ToList();

        var expenseLines = accounts
            .Where(account => account.Type == LedgerRules.ExpenseAccountType)
            .Select(account => ToLine(account, account.Debit - account.Credit))
            .Where(line => line.Amount != 0m)
            .OrderBy(line => line.Code, StringComparer.Ordinal)
            .ToList();

        var revenueTotal = revenueLines.Sum(line => line.Amount);
        var expenseTotal = expenseLines.Sum(line => line.Amount);

        var report = new ProfitAndLossDto
        {
            From = from,
            To = to,
            RevenueTotal = revenueTotal,
            ExpenseTotal = expenseTotal,
            NetProfit = revenueTotal - expenseTotal,
            RevenueLines = revenueLines,
            ExpenseLines = expenseLines,
            Meta = BuildMeta("ProfitAndLoss", nowUtc, new Dictionary<string, object?>
            {
                ["from"] = from,
                ["to"] = to
            })
        };

        return GenericResult<ProfitAndLossDto>.Success(report);
    }

    // ---------------------------------------------------------------- E175

    public async Task<GenericResult<CashFlowReportDto>> GetCashFlowAsync(
        GetCashFlowQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var (from, to, periodError) = ResolvePeriod(query.From, query.To, DateOnly.FromDateTime(nowUtc), required: false);
        if (periodError is not null)
            return GenericResult<CashFlowReportDto>.Failure(periodError);

        if (!TryParseOptionalGroupBy<CashFlowGroupBy>(query.GroupBy, out var requestedGroupBy))
            return GenericResult<CashFlowReportDto>.Failure(ReportErrors.InvalidGroupBy);

        var groupBy = requestedGroupBy ?? CashFlowGroupBy.Month;

        var movements = await _reports.GetCashMovementsAsync(from, to, cancellationToken);

        // Direct method: money in = debits on the cash accounts, money out = credits on them.
        // The direct/indirect choice is still TBD (DR-19).
        var series = new List<CashFlowPointDto>();
        if (groupBy == CashFlowGroupBy.Month)
        {
            var cursor = new DateOnly(from.Year, from.Month, 1);
            while (cursor <= to)
            {
                var monthStart = cursor;
                var monthEnd = cursor.AddMonths(1).AddDays(-1);
                series.Add(BuildPoint(MonthKey(monthStart.Year, monthStart.Month), movements, monthStart, monthEnd));
                cursor = cursor.AddMonths(1);
            }
        }
        else
        {
            var cursor = StartOfWeek(from);
            while (cursor <= to)
            {
                series.Add(BuildPoint(cursor.ToString("yyyy-MM-dd"), movements, cursor, cursor.AddDays(6)));
                cursor = cursor.AddDays(7);
            }
        }

        var inflow = series.Sum(point => point.Inflow);
        var outflow = series.Sum(point => point.Outflow);

        var report = new CashFlowReportDto
        {
            From = from,
            To = to,
            Inflow = inflow,
            Outflow = outflow,
            Net = inflow - outflow,
            Series = series,
            Meta = BuildMeta("CashFlow", nowUtc, new Dictionary<string, object?>
            {
                ["from"] = from,
                ["to"] = to,
                ["groupBy"] = groupBy.ToString()
            })
        };

        return GenericResult<CashFlowReportDto>.Success(report);
    }

    // ---------------------------------------------------------------- E176

    public async Task<GenericResult<TrialBalanceDto>> GetTrialBalanceAsync(
        GetTrialBalanceQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var hasAsOf = query.AsOfDate is not null;
        var hasPeriod = query.From is not null || query.To is not null;

        // Exactly one of: asOfDate, or from and to together.
        if (hasAsOf == hasPeriod || (hasPeriod && (query.From is null || query.To is null)))
            return GenericResult<TrialBalanceDto>.Failure(ReportErrors.TrialBalanceParametersInvalid);

        DateOnly? from = null;
        var to = query.AsOfDate ?? query.To!.Value;

        if (hasPeriod)
        {
            var (periodFrom, periodTo, periodError) = ResolvePeriod(query.From, query.To, to, required: true);
            if (periodError is not null)
                return GenericResult<TrialBalanceDto>.Failure(periodError);

            from = periodFrom;
            to = periodTo;
        }

        string? type = null;
        if (!string.IsNullOrWhiteSpace(query.Type))
        {
            if (!Enum.TryParse<AccountType>(query.Type, true, out var parsedType) || !Enum.IsDefined(parsedType))
                return GenericResult<TrialBalanceDto>.Failure(ReportErrors.InvalidAccountType);

            type = parsedType.ToString();
        }

        var accounts = await _reports.GetAccountTotalsAsync(from, to, type, cancellationToken);

        var rows = accounts
            .Select(account =>
            {
                var net = account.Debit - account.Credit;
                return new TrialBalanceAccountDto
                {
                    AccountId = account.AccountId,
                    Code = account.Code,
                    Name = account.Name,
                    Type = account.Type,
                    DebitBalance = net > 0m ? net : 0m,
                    CreditBalance = net < 0m ? -net : 0m
                };
            })
            .Where(row => query.IncludeZeroBalances || row.DebitBalance != 0m || row.CreditBalance != 0m)
            .OrderBy(row => row.Code, StringComparer.Ordinal)
            .ToList();

        var totalDebit = rows.Sum(row => row.DebitBalance);
        var totalCredit = rows.Sum(row => row.CreditBalance);
        var isBalanced = totalDebit == totalCredit;

        var dto = new TrialBalanceDto
        {
            AsOfDate = to,
            From = from,
            Accounts = rows,
            TotalDebit = totalDebit,
            TotalCredit = totalCredit,
            IsBalanced = isBalanced,
            IntegrityIncident = !isBalanced
        };

        return GenericResult<TrialBalanceDto>.Success(dto);
    }

    // ---------------------------------------------------------------- E177

    public async Task<GenericResult<FinancialKpisDto>> GetFinancialKpisAsync(
        GetFinancialKpisQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(nowUtc);

        var (from, to, periodError) = ResolvePeriod(query.From, query.To, today, required: false);
        if (periodError is not null)
            return GenericResult<FinancialKpisDto>.Failure(periodError);

        // Same sources as the management dashboard, so both always agree (AC-17).
        var accounts = await _reports.GetAccountTotalsAsync(from, to, accountType: null, cancellationToken);
        var cashPosition = await _dashboard.GetCashBalanceAsync(to, cancellationToken);
        var receivables = await _dashboard.GetReceivablesAsync(today, cancellationToken);
        var collection = await _reports.GetCollectionFiguresAsync(from, to, cancellationToken);

        var revenue = accounts
            .Where(account => account.Type == LedgerRules.RevenueAccountType)
            .Sum(account => account.Credit - account.Debit);

        var expenses = accounts
            .Where(account => account.Type == LedgerRules.ExpenseAccountType)
            .Sum(account => account.Debit - account.Credit);

        // The collection-rate formula is backend-defined (TBD in the SRS, DR-19).
        var collectionRate = collection.Invoiced > 0m
            ? Math.Round(collection.Collected * 100m / collection.Invoiced, 1, MidpointRounding.AwayFromZero)
            : (decimal?)null;

        var unavailable = new List<string>();
        if (collectionRate is null)
            unavailable.Add("collectionRate");

        var dto = new FinancialKpisDto
        {
            TotalRevenue = revenue,
            TotalExpenses = expenses,
            NetProfit = revenue - expenses,
            OutstandingReceivables = receivables.Outstanding,
            OverdueAmount = receivables.Overdue,
            CollectionRate = collectionRate,
            CashPosition = cashPosition,
            Unavailable = unavailable,
            Meta = BuildMeta("FinancialKpis", nowUtc, new Dictionary<string, object?>
            {
                ["from"] = from,
                ["to"] = to
            })
        };

        return GenericResult<FinancialKpisDto>.Success(dto);
    }

    /// <inheritdoc />
    public async Task<GenericResult<EmployeePerformanceDto>> GetEmployeePerformanceAsync(
        Guid employeeId, DateOnly? requestedFrom, DateOnly? requestedTo,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser is not { IsAuthenticated: true } ||
            !_currentUser.IsInRole(RoleConstants.Manager) || !_currentUser.EmployeeId.HasValue)
            return GenericResult<EmployeePerformanceDto>.Failure(ReportErrors.Forbidden);

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        var from = requestedFrom ?? new DateOnly(today.Year, 1, 1);
        var to = requestedTo ?? today;
        if (from > to || to.DayNumber - from.DayNumber > MaximumPeriodDays)
            return GenericResult<EmployeePerformanceDto>.Failure(ReportErrors.InvalidPeriod);

        var row = await _reports.GetEmployeePerformanceAsync(
            _currentUser.EmployeeId.Value, employeeId, from, to, cancellationToken);
        if (row is null)
            return GenericResult<EmployeePerformanceDto>.Failure(ReportErrors.EmployeeNotFound);

        return GenericResult<EmployeePerformanceDto>.Success(new EmployeePerformanceDto
        {
            EmployeeId = row.EmployeeId,
            CompletedTasks = row.CompletedTasks,
            OnTimeRate = ToPercentage(row.OnTimeTasks, row.CompletedTasks),
            OverdueTasks = row.OverdueTasks,
            LoggedHours = row.LoggedHours
        });
    }

    // ------------------------------------------------------------- helpers

    private sealed record RevenueSlice(
        int Year,
        int Month,
        InvoiceAttribution? Attribution,
        Guid? ServiceId,
        string? ServiceName,
        decimal Amount);

    private sealed record ExpenseSlice(int Year, int Month, ExpenseAttribution? Attribution, decimal Amount);

    /// <summary>When "required" is false a missing period defaults to year-to-date, like the dashboards.</summary>
    private static (DateOnly From, DateOnly To, string? Error) ResolvePeriod(
        DateOnly? requestedFrom,
        DateOnly? requestedTo,
        DateOnly today,
        bool required)
    {
        if (required && (requestedFrom is null || requestedTo is null))
            return (default, default, ReportErrors.PeriodRequired);

        var from = requestedFrom ?? new DateOnly(today.Year, 1, 1);
        var to = requestedTo ?? today;

        if (from > to)
            return (from, to, ReportErrors.InvalidPeriod);

        if (to.DayNumber - from.DayNumber > MaximumPeriodDays)
            return (from, to, ReportErrors.PeriodTooLong);

        return (from, to, null);
    }

    /// <summary>Empty text is valid and means "no grouping". Numbers and unknown names are rejected.</summary>
    private static bool TryParseOptionalGroupBy<TEnum>(string? value, out TEnum? result)
        where TEnum : struct, Enum
    {
        result = null;

        if (string.IsNullOrWhiteSpace(value))
            return true;

        // Letters only, so "1" is not accepted as a number for an enum value.
        if (!value.All(char.IsLetter) ||
            !Enum.TryParse<TEnum>(value, true, out var parsed) ||
            !Enum.IsDefined(parsed))
            return false;

        result = parsed;
        return true;
    }

    private static ReportMetaDto BuildMeta(string report, DateTime generatedAt, Dictionary<string, object?> parameters)
        => new()
        {
            Report = report,
            Parameters = parameters
                .Where(parameter => parameter.Value is not null)
                .ToDictionary(parameter => parameter.Key, parameter => parameter.Value),
            GeneratedAt = generatedAt,
            DataSource = "PostedLedger"
        };

    private static AgingBucketDto Bucket(string name, IEnumerable<ReceivableInvoiceDto> invoices)
        => new() { Bucket = name, Amount = invoices.Sum(invoice => invoice.RemainingBalance) };

    private static decimal? ToPercentage(int part, int whole)
        => whole == 0 ? null : Math.Round(part * 100m / whole, 1, MidpointRounding.AwayFromZero);

    private static string MonthKey(int year, int month) => $"{year:D4}-{month:D2}";

    private static DateOnly StartOfWeek(DateOnly date)
        => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    private static (string Key, string Label, decimal Amount) ContextOf(ExpenseSlice slice)
    {
        var attribution = slice.Attribution;

        if (attribution?.AssignmentId is { } assignmentId)
            return ($"assignment:{assignmentId}", attribution.AssignmentName ?? UnassignedLabel, slice.Amount);

        if (attribution?.ContractId is { } contractId)
            return ($"contract:{contractId}", attribution.ContractNumber ?? UnassignedLabel, slice.Amount);

        return (UnassignedKey, UnassignedLabel, slice.Amount);
    }

    /// <summary>Sums amounts per key. Months read oldest first; everything else biggest first.</summary>
    private static List<ReportBreakdownItemDto> Summarize(
        IEnumerable<(string Key, string Label, decimal Amount)> items,
        bool orderByKey)
    {
        var summed = items
            .GroupBy(item => item.Key)
            .Select(group => new ReportBreakdownItemDto
            {
                Key = group.Key,
                Label = group.First().Label,
                Amount = group.Sum(item => item.Amount)
            })
            .Where(item => item.Amount != 0m);

        return (orderByKey
                ? summed.OrderBy(item => item.Key, StringComparer.Ordinal)
                : summed.OrderByDescending(item => item.Amount).ThenBy(item => item.Label, StringComparer.Ordinal))
            .ToList();
    }

    private static ProfitAndLossLineDto ToLine(AccountTotalRow account, decimal amount) => new()
    {
        AccountId = account.AccountId,
        Code = account.Code,
        Name = account.Name,
        Amount = amount
    };

    private static CashFlowPointDto BuildPoint(
        string period,
        IReadOnlyList<CashMovementRow> movements,
        DateOnly start,
        DateOnly end)
    {
        var inRange = movements.Where(movement => movement.Date >= start && movement.Date <= end).ToList();
        var inflow = inRange.Sum(movement => movement.Debit);
        var outflow = inRange.Sum(movement => movement.Credit);

        return new CashFlowPointDto
        {
            Period = period,
            Inflow = inflow,
            Outflow = outflow,
            Net = inflow - outflow
        };
    }
}
