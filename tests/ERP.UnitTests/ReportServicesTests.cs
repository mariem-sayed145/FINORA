using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.DTOs.Accounting;
using ERP.Application.DTOs.Reports;
using ERP.Application.Repositories.Dashboards;
using ERP.Application.Repositories.Reports;
using ERP.Application.Services.Implementations.Reports;
using Moq;

namespace ERP.UnitTests;

public class ReportServicesTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 7, 9, 30, 0, TimeSpan.Zero);

    private static readonly DateOnly From = new(2026, 8, 1);
    private static readonly DateOnly To = new(2026, 10, 31);

    // ------------------------------------------------------------- revenue

    [Fact]
    public async Task Revenue_requires_both_dates()
    {
        var result = await CreateService(new FakeReportRepository())
            .GetRevenueReportAsync(new GetRevenueReportQueryDto { From = From });

        Assert.Equal(ReportErrors.PeriodRequired, result.Error);
    }

    [Fact]
    public async Task Revenue_rejects_a_period_where_from_is_after_to()
    {
        var result = await CreateService(new FakeReportRepository())
            .GetRevenueReportAsync(new GetRevenueReportQueryDto { From = To, To = From });

        Assert.Equal(ReportErrors.InvalidPeriod, result.Error);
    }

    [Theory]
    [InlineData("Banana")]
    [InlineData("5")]
    public async Task Revenue_rejects_an_unknown_group_by(string groupBy)
    {
        var result = await CreateService(new FakeReportRepository())
            .GetRevenueReportAsync(new GetRevenueReportQueryDto { From = From, To = To, GroupBy = groupBy });

        Assert.Equal(ReportErrors.InvalidGroupBy, result.Error);
    }

    [Fact]
    public async Task Revenue_groups_by_month_oldest_first_and_total_matches()
    {
        var repository = new FakeReportRepository
        {
            Ledger =
            [
                new LedgerSourceTotal(2026, 9, "Manual", null, 0m, 500m),
                new LedgerSourceTotal(2026, 8, "Manual", null, 0m, 1000m),
                new LedgerSourceTotal(2026, 8, "Manual", null, 100m, 0m)
            ]
        };

        var result = await CreateService(repository)
            .GetRevenueReportAsync(new GetRevenueReportQueryDto { From = From, To = To, GroupBy = "month" });

        var report = result.Data!;
        Assert.Equal(1400m, report.TotalRevenue);
        Assert.Equal(new[] { "2026-08", "2026-09" }, report.Breakdown.Select(item => item.Key).ToArray());
        Assert.Equal(900m, report.Breakdown[0].Amount);
        Assert.Equal("Revenue", report.Meta.Report);
    }

    [Fact]
    public async Task Revenue_client_filter_leaves_out_entries_that_are_not_linked_to_that_client()
    {
        var clientA = Guid.NewGuid();
        var clientB = Guid.NewGuid();
        var invoiceA = Guid.NewGuid();
        var invoiceB = Guid.NewGuid();

        var repository = new FakeReportRepository
        {
            Ledger =
            [
                new LedgerSourceTotal(2026, 9, "Invoice", invoiceA, 0m, 600m),
                new LedgerSourceTotal(2026, 9, "Invoice", invoiceB, 0m, 400m),
                new LedgerSourceTotal(2026, 9, "Manual", null, 0m, 100m)
            ],
            Invoices =
            [
                new InvoiceAttribution(invoiceA, clientA, "Client A", null, null),
                new InvoiceAttribution(invoiceB, clientB, "Client B", null, null)
            ]
        };

        var result = await CreateService(repository)
            .GetRevenueReportAsync(new GetRevenueReportQueryDto { From = From, To = To, ClientId = clientA });

        Assert.Equal(600m, result.Data!.TotalRevenue);
    }

    [Fact]
    public async Task Revenue_groups_by_client_and_keeps_unlinked_entries_as_unassigned()
    {
        var invoiceA = Guid.NewGuid();
        var clientA = Guid.NewGuid();

        var repository = new FakeReportRepository
        {
            Ledger =
            [
                new LedgerSourceTotal(2026, 9, "Invoice", invoiceA, 0m, 600m),
                new LedgerSourceTotal(2026, 9, "Manual", null, 0m, 100m)
            ],
            Invoices = [new InvoiceAttribution(invoiceA, clientA, "Client A", null, null)]
        };

        var result = await CreateService(repository)
            .GetRevenueReportAsync(new GetRevenueReportQueryDto { From = From, To = To, GroupBy = "Client" });

        var breakdown = result.Data!.Breakdown;
        Assert.Equal("Client A", breakdown[0].Label);
        Assert.Equal(600m, breakdown[0].Amount);
        Assert.Equal("Unassigned", breakdown[1].Label);
        Assert.Equal(700m, result.Data.TotalRevenue);
    }

    [Fact]
    public async Task Revenue_splits_an_invoice_between_services_without_losing_a_cent()
    {
        var invoice = Guid.NewGuid();

        var repository = new FakeReportRepository
        {
            Ledger = [new LedgerSourceTotal(2026, 9, "Invoice", invoice, 0m, 100m)],
            Invoices = [new InvoiceAttribution(invoice, Guid.NewGuid(), "Client", null, null)],
            Shares =
            [
                new InvoiceServiceShare(invoice, Guid.NewGuid(), "S1", 1m),
                new InvoiceServiceShare(invoice, Guid.NewGuid(), "S2", 1m),
                new InvoiceServiceShare(invoice, Guid.NewGuid(), "S3", 1m)
            ]
        };

        var result = await CreateService(repository)
            .GetRevenueReportAsync(new GetRevenueReportQueryDto { From = From, To = To, GroupBy = "Service" });

        var report = result.Data!;
        Assert.Equal(3, report.Breakdown.Count);
        Assert.Equal(100m, report.Breakdown.Sum(item => item.Amount));
        Assert.Equal(100m, report.TotalRevenue);
    }

    // ------------------------------------------------------------ expenses

    [Fact]
    public async Task Expenses_group_by_context_uses_the_assignment_first_then_the_contract()
    {
        var withAssignment = Guid.NewGuid();
        var withContract = Guid.NewGuid();
        var category = Guid.NewGuid();

        var repository = new FakeReportRepository
        {
            Ledger =
            [
                new LedgerSourceTotal(2026, 9, "Expense", withAssignment, 300m, 0m),
                new LedgerSourceTotal(2026, 9, "Expense", withContract, 200m, 0m)
            ],
            Expenses =
            [
                new ExpenseAttribution(withAssignment, category, "Travel", Guid.NewGuid(), "CTR-1", Guid.NewGuid(), "Assignment 1", null),
                new ExpenseAttribution(withContract, category, "Travel", Guid.NewGuid(), "CTR-2", null, null, null)
            ]
        };

        var result = await CreateService(repository)
            .GetExpenseReportAsync(new GetExpenseReportQueryDto { From = From, To = To, GroupBy = "Context" });

        var breakdown = result.Data!.Breakdown;
        Assert.Equal("Assignment 1", breakdown[0].Label);
        Assert.Equal("CTR-2", breakdown[1].Label);
        Assert.Equal(500m, result.Data.TotalExpenses);
    }

    [Fact]
    public async Task Expenses_department_filter_excludes_entries_without_an_expense_record()
    {
        var department = Guid.NewGuid();
        var expense = Guid.NewGuid();

        var repository = new FakeReportRepository
        {
            Ledger =
            [
                new LedgerSourceTotal(2026, 9, "Expense", expense, 300m, 0m),
                new LedgerSourceTotal(2026, 9, "Manual", null, 999m, 0m)
            ],
            Expenses = [new ExpenseAttribution(expense, Guid.NewGuid(), "Travel", null, null, null, null, department)]
        };

        var result = await CreateService(repository)
            .GetExpenseReportAsync(new GetExpenseReportQueryDto { From = From, To = To, DepartmentId = department });

        Assert.Equal(300m, result.Data!.TotalExpenses);
    }

    // -------------------------------------------------------- profit & loss

    [Fact]
    public async Task Profit_and_loss_drops_zero_accounts_and_ignores_other_types()
    {
        var repository = new FakeReportRepository
        {
            Accounts =
            [
                Account("1100", "Cash", "Asset", 5000m, 0m),
                Account("4100", "Revenue A", "Revenue", 0m, 1000m),
                Account("4200", "Revenue B", "Revenue", 0m, 0m),
                Account("5100", "Salaries", "Expense", 300m, 100m),
                Account("5200", "Office", "Expense", 50m, 50m)
            ]
        };

        var result = await CreateService(repository)
            .GetProfitAndLossAsync(new GetProfitAndLossQueryDto { From = From, To = To });

        var report = result.Data!;
        Assert.Equal(1000m, report.RevenueTotal);
        Assert.Equal(200m, report.ExpenseTotal);
        Assert.Equal(800m, report.NetProfit);
        Assert.Single(report.RevenueLines);
        Assert.Single(report.ExpenseLines);
    }

    // ----------------------------------------------------------- cash flow

    [Fact]
    public async Task Cash_flow_by_month_includes_months_without_movements()
    {
        var repository = new FakeReportRepository
        {
            Cash =
            [
                new CashMovementRow(new DateOnly(2026, 8, 20), 100m, 0m),
                new CashMovementRow(new DateOnly(2026, 10, 5), 0m, 30m)
            ]
        };

        var result = await CreateService(repository).GetCashFlowAsync(
            new GetCashFlowQueryDto { From = new DateOnly(2026, 8, 15), To = new DateOnly(2026, 10, 10) });

        var report = result.Data!;
        Assert.Equal(new[] { "2026-08", "2026-09", "2026-10" }, report.Series.Select(point => point.Period).ToArray());
        Assert.Equal(0m, report.Series[1].Net);
        Assert.Equal(100m, report.Inflow);
        Assert.Equal(30m, report.Outflow);
        Assert.Equal(70m, report.Net);
    }

    [Fact]
    public async Task Cash_flow_by_week_starts_each_week_on_monday()
    {
        var result = await CreateService(new FakeReportRepository()).GetCashFlowAsync(
            new GetCashFlowQueryDto
            {
                From = new DateOnly(2026, 11, 4),
                To = new DateOnly(2026, 11, 10),
                GroupBy = "Week"
            });

        Assert.Equal(
            new[] { "2026-11-02", "2026-11-09" },
            result.Data!.Series.Select(point => point.Period).ToArray());
    }

    [Fact]
    public async Task Cash_flow_rejects_an_unknown_group_by()
    {
        var result = await CreateService(new FakeReportRepository())
            .GetCashFlowAsync(new GetCashFlowQueryDto { GroupBy = "Day" });

        Assert.Equal(ReportErrors.InvalidGroupBy, result.Error);
    }

    // -------------------------------------------------------- trial balance

    [Fact]
    public async Task Trial_balance_needs_exactly_one_of_as_of_date_or_a_full_period()
    {
        var service = CreateService(new FakeReportRepository());

        var both = await service.GetTrialBalanceAsync(new GetTrialBalanceQueryDto { AsOfDate = To, From = From, To = To });
        var neither = await service.GetTrialBalanceAsync(new GetTrialBalanceQueryDto());
        var half = await service.GetTrialBalanceAsync(new GetTrialBalanceQueryDto { From = From });

        Assert.Equal(ReportErrors.TrialBalanceParametersInvalid, both.Error);
        Assert.Equal(ReportErrors.TrialBalanceParametersInvalid, neither.Error);
        Assert.Equal(ReportErrors.TrialBalanceParametersInvalid, half.Error);
    }

    [Fact]
    public async Task Trial_balance_rejects_an_unknown_account_type()
    {
        var result = await CreateService(new FakeReportRepository())
            .GetTrialBalanceAsync(new GetTrialBalanceQueryDto { AsOfDate = To, Type = "Banana" });

        Assert.Equal(ReportErrors.InvalidAccountType, result.Error);
    }

    [Fact]
    public async Task Trial_balance_hides_zero_balances_unless_asked_and_flags_a_mismatch()
    {
        var repository = new FakeReportRepository
        {
            Accounts =
            [
                Account("1100", "Cash", "Asset", 100m, 0m),
                Account("4100", "Revenue", "Revenue", 0m, 100m),
                Account("5100", "Salaries", "Expense", 50m, 50m)
            ]
        };
        var service = CreateService(repository);

        var balanced = await service.GetTrialBalanceAsync(new GetTrialBalanceQueryDto { AsOfDate = To });
        var withZero = await service.GetTrialBalanceAsync(
            new GetTrialBalanceQueryDto { AsOfDate = To, IncludeZeroBalances = true });

        Assert.Equal(2, balanced.Data!.Accounts.Count);
        Assert.True(balanced.Data.IsBalanced);
        Assert.False(balanced.Data.IntegrityIncident);
        Assert.Equal(100m, balanced.Data.TotalDebit);
        Assert.Equal(3, withZero.Data!.Accounts.Count);

        var unbalanced = new FakeReportRepository
        {
            Accounts =
            [
                Account("1100", "Cash", "Asset", 110m, 0m),
                Account("4100", "Revenue", "Revenue", 0m, 100m)
            ]
        };

        var mismatch = await CreateService(unbalanced)
            .GetTrialBalanceAsync(new GetTrialBalanceQueryDto { AsOfDate = To });

        Assert.True(mismatch.IsSuccess);
        Assert.False(mismatch.Data!.IsBalanced);
        Assert.True(mismatch.Data.IntegrityIncident);
    }

    // ----------------------------------------------------------------- KPIs

    [Fact]
    public async Task Financial_kpis_calculate_the_collection_rate_from_payments_and_invoices()
    {
        var repository = new FakeReportRepository
        {
            Accounts =
            [
                Account("4100", "Revenue", "Revenue", 0m, 1000m),
                Account("5100", "Salaries", "Expense", 400m, 0m)
            ],
            Collection = new CollectionFigures(200m, 50m)
        };

        var result = await CreateService(repository, cash: 700m, outstanding: 90m, overdue: 30m)
            .GetFinancialKpisAsync(new GetFinancialKpisQueryDto { From = From, To = To });

        var kpis = result.Data!;
        Assert.Equal(1000m, kpis.TotalRevenue);
        Assert.Equal(400m, kpis.TotalExpenses);
        Assert.Equal(600m, kpis.NetProfit);
        Assert.Equal(25.0m, kpis.CollectionRate);
        Assert.Equal(700m, kpis.CashPosition);
        Assert.Equal(90m, kpis.OutstandingReceivables);
        Assert.Equal(30m, kpis.OverdueAmount);
        Assert.Empty(kpis.Unavailable);
    }

    [Fact]
    public async Task Financial_kpis_mark_the_collection_rate_unavailable_when_nothing_was_invoiced()
    {
        var result = await CreateService(new FakeReportRepository())
            .GetFinancialKpisAsync(new GetFinancialKpisQueryDto());

        Assert.Null(result.Data!.CollectionRate);
        Assert.Contains("collectionRate", result.Data.Unavailable);
        Assert.Equal(new DateOnly(2026, 1, 1), result.Data.Meta.Parameters["from"]);
    }

    // ------------------------------------------------- accounts receivable

    [Fact]
    public async Task Receivable_report_sums_all_open_invoices_and_puts_each_one_in_its_aging_bucket()
    {
        var asOf = new DateOnly(2026, 11, 2);
        var repository = new FakeReportRepository
        {
            OpenInvoices =
            [
                Invoice("INV-1", asOf.AddDays(30), 100m),    // not due yet
                Invoice("INV-2", asOf.AddDays(-1), 200m),    // 1 day
                Invoice("INV-3", asOf.AddDays(-30), 300m),   // 30 days
                Invoice("INV-4", asOf.AddDays(-31), 400m),   // 31 days
                Invoice("INV-5", asOf.AddDays(-90), 500m),   // 90 days
                Invoice("INV-6", asOf.AddDays(-91), 600m)    // 91 days
            ]
        };

        var result = await CreateService(repository)
            .GetAccountsReceivableAsync(new GetAccountsReceivableQueryDto { AsOfDate = asOf });

        var report = result.Data!;
        Assert.Equal(2100m, report.TotalOutstanding);
        Assert.Equal(2000m, report.TotalOverdue);
        Assert.Equal(
            new[] { "Current", "1-30", "31-60", "61-90", "90+" },
            report.AgingBuckets.Select(bucket => bucket.Bucket).ToArray());
        Assert.Equal(
            new[] { 100m, 500m, 400m, 500m, 600m },
            report.AgingBuckets.Select(bucket => bucket.Amount).ToArray());
    }

    [Fact]
    public async Task Receivable_report_subtracts_payments_and_pages_the_invoice_list()
    {
        var asOf = new DateOnly(2026, 11, 2);
        var repository = new FakeReportRepository
        {
            OpenInvoices =
            [
                Invoice("INV-1", asOf.AddDays(-10), 1000m, paid: 400m),
                Invoice("INV-2", asOf.AddDays(-20), 500m),
                Invoice("INV-3", asOf.AddDays(-30), 300m)
            ]
        };

        var result = await CreateService(repository).GetAccountsReceivableAsync(
            new GetAccountsReceivableQueryDto { AsOfDate = asOf, Page = 2, PageSize = 2, SortBy = "dueDate" });

        var report = result.Data!;
        Assert.Equal(1400m, report.TotalOutstanding);
        Assert.Equal(3, report.TotalCount);
        Assert.Equal(2, report.TotalPages);
        Assert.Single(report.Invoices);
        Assert.Equal("INV-1", report.Invoices[0].InvoiceNumber);
        Assert.Equal(600m, report.Invoices[0].RemainingBalance);
        Assert.Equal(10, report.Invoices[0].DaysOverdue);
    }

    [Fact]
    public async Task Receivable_report_can_sort_by_remaining_balance_biggest_first()
    {
        var asOf = new DateOnly(2026, 11, 2);
        var repository = new FakeReportRepository
        {
            OpenInvoices = [Invoice("SMALL", asOf, 100m), Invoice("BIG", asOf, 900m)]
        };

        var result = await CreateService(repository).GetAccountsReceivableAsync(
            new GetAccountsReceivableQueryDto { AsOfDate = asOf, SortBy = "remainingBalance" });

        Assert.Equal("BIG", result.Data!.Invoices[0].InvoiceNumber);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task Receivable_report_rejects_invalid_paging(int page, int pageSize)
    {
        var result = await CreateService(new FakeReportRepository())
            .GetAccountsReceivableAsync(new GetAccountsReceivableQueryDto { Page = page, PageSize = pageSize });

        Assert.Equal(ReportErrors.InvalidPaging, result.Error);
    }

    [Fact]
    public async Task Receivable_report_rejects_an_unknown_sort()
    {
        var result = await CreateService(new FakeReportRepository())
            .GetAccountsReceivableAsync(new GetAccountsReceivableQueryDto { SortBy = "colour" });

        Assert.Equal(ReportErrors.InvalidSort, result.Error);
    }

    [Fact]
    public async Task Receivable_report_compares_the_total_with_the_receivable_ledger()
    {
        var asOf = new DateOnly(2026, 11, 2);
        var repository = new FakeReportRepository
        {
            OpenInvoices = [Invoice("INV-1", asOf, 1000m)],
            ReceivableBalance = 1000m
        };

        var matching = await CreateService(repository)
            .GetAccountsReceivableAsync(new GetAccountsReceivableQueryDto { AsOfDate = asOf });

        Assert.True(matching.Data!.IsReconciled);
        Assert.Equal(0m, matching.Data.ReconciliationDifference);

        var mismatching = await CreateService(new FakeReportRepository
            {
                OpenInvoices = [Invoice("INV-1", asOf, 1000m)],
                ReceivableBalance = 700m
            })
            .GetAccountsReceivableAsync(new GetAccountsReceivableQueryDto { AsOfDate = asOf });

        Assert.False(mismatching.Data!.IsReconciled);
        Assert.Equal(300m, mismatching.Data.ReconciliationDifference);

        var filtered = await CreateService(repository).GetAccountsReceivableAsync(
            new GetAccountsReceivableQueryDto { AsOfDate = asOf, ClientId = Guid.NewGuid() });

        Assert.Null(filtered.Data!.IsReconciled);
        Assert.Null(filtered.Data.ReceivableLedgerBalance);
    }

    // ---------------------------------------------------- operational KPIs

    [Fact]
    public async Task Operational_kpis_reject_an_unknown_employee()
    {
        var result = await CreateService(new FakeReportRepository(), employeeExists: false)
            .GetOperationalKpisAsync(new GetOperationalKpisQueryDto { EmployeeId = Guid.NewGuid() });

        Assert.Equal(ReportErrors.EmployeeNotFound, result.Error);
    }

    [Fact]
    public async Task Operational_kpis_company_wide_use_the_dashboard_figures_and_calculate_rates()
    {
        var result = await CreateService(
                new FakeReportRepository(),
                snapshot: new OperationalSnapshot(4, 8, 6, 5, 2))
            .GetOperationalKpisAsync(new GetOperationalKpisQueryDto());

        var report = result.Data!;
        Assert.Equal(4, report.ActiveAssignments);
        Assert.Equal(75.0m, report.TaskCompletionRate);
        Assert.Equal(83.3m, report.OnTimeDeliveryRate);
        Assert.Equal(2, report.OverdueTasks);
        Assert.Empty(report.Unavailable);
    }

    [Fact]
    public async Task Operational_kpis_for_one_employee_use_the_filtered_figures_and_mark_empty_rates_unavailable()
    {
        var repository = new FakeReportRepository
        {
            FilteredSnapshot = new OperationalSnapshot(0, 0, 0, 0, 0),
            Workload = [new WorkloadRow(Guid.NewGuid(), "Someone", 3, 1)]
        };

        var result = await CreateService(repository, snapshot: new OperationalSnapshot(99, 99, 99, 99, 99))
            .GetOperationalKpisAsync(new GetOperationalKpisQueryDto { EmployeeId = Guid.NewGuid() });

        var report = result.Data!;
        Assert.Equal(0, report.ActiveAssignments);
        Assert.Null(report.TaskCompletionRate);
        Assert.Null(report.OnTimeDeliveryRate);
        Assert.Equal(new[] { "taskCompletionRate", "onTimeDeliveryRate" }, report.Unavailable.ToArray());
        Assert.Equal(3, report.Workload[0].OpenTasks);
    }

    [Fact]
    public async Task Employee_performance_is_manager_scoped_and_maps_rates_and_hours()
    {
        var managerId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();
        var repository = new FakeReportRepository
        {
            EmployeePerformance = new EmployeePerformanceRow(employeeId, 8, 6, 2, 14.5m)
        };
        var service = CreateService(repository, currentUser: new TestManagerUser(managerId));

        var result = await service.GetEmployeePerformanceAsync(employeeId, From, To);

        Assert.True(result.IsSuccess);
        Assert.Equal(employeeId, result.Data!.EmployeeId);
        Assert.Equal(8, result.Data.CompletedTasks);
        Assert.Equal(75m, result.Data.OnTimeRate);
        Assert.Equal(2, result.Data.OverdueTasks);
        Assert.Equal(14.5m, result.Data.LoggedHours);
        Assert.Equal(managerId, repository.LastPerformanceManagerId);
        Assert.Equal(employeeId, repository.LastPerformanceEmployeeId);
        Assert.Equal(From, repository.LastPerformanceFrom);
        Assert.Equal(To, repository.LastPerformanceTo);
    }

    [Fact]
    public async Task Employee_performance_rejects_non_manager_before_querying_data()
    {
        var repository = new FakeReportRepository();

        var result = await CreateService(repository)
            .GetEmployeePerformanceAsync(Guid.NewGuid(), From, To);

        Assert.Equal(ReportErrors.Forbidden, result.Error);
        Assert.Null(repository.LastPerformanceEmployeeId);
    }

    [Fact]
    public async Task Employee_performance_rejects_invalid_and_overlong_periods()
    {
        var service = CreateService(new FakeReportRepository(), currentUser: new TestManagerUser(Guid.NewGuid()));

        var reversed = await service.GetEmployeePerformanceAsync(Guid.NewGuid(), To, From);
        var tooLong = await service.GetEmployeePerformanceAsync(
            Guid.NewGuid(), new DateOnly(2020, 1, 1), new DateOnly(2026, 1, 1));

        Assert.Equal(ReportErrors.InvalidPeriod, reversed.Error);
        Assert.Equal(ReportErrors.InvalidPeriod, tooLong.Error);
    }

    // -------------------------------------------------------------- helpers

    private static ReceivableInvoiceRow Invoice(string number, DateOnly dueDate, decimal total, decimal paid = 0m)
        => new(Guid.NewGuid(), number, Guid.NewGuid(), "Client", dueDate.AddDays(-30), dueDate, total, paid);

    private static AccountTotalRow Account(string code, string name, string type, decimal debit, decimal credit)
        => new(Guid.NewGuid(), code, name, type, debit, credit);

    private static ReportServices CreateService(
        FakeReportRepository repository,
        decimal cash = 0m,
        decimal outstanding = 0m,
        decimal overdue = 0m,
        bool employeeExists = true,
        OperationalSnapshot? snapshot = null,
        ICurrentUser? currentUser = null)
    {
        var dashboard = new Mock<IDashboardRepository>();
        dashboard
            .Setup(item => item.GetCashBalanceAsync(It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(cash);
        dashboard
            .Setup(item => item.GetReceivablesAsync(It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReceivablesSnapshot(outstanding, overdue));

        dashboard
            .Setup(item => item.EmployeeExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(employeeExists);
        dashboard
            .Setup(item => item.GetOperationalSnapshotAsync(
                It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(snapshot ?? new OperationalSnapshot(0, 0, 0, 0, 0));

        return new ReportServices(repository, dashboard.Object, new FixedTimeProvider(Now), currentUser ?? new TestAdminUser());
    }

    private sealed class TestAdminUser : ICurrentUser
    {
        public Guid? UserId => Guid.Parse("11111111-1111-1111-1111-111111111111");
        public Guid? EmployeeId => Guid.Parse("22222222-2222-2222-2222-222222222222");
        public string? Email => "admin@finora.local";
        public IReadOnlyList<string> Roles => [RoleConstants.Admin];
        public IReadOnlyList<string> Permissions => PermissionConstants.All;
        public bool IsAuthenticated => true;
        public bool MustChangePassword => false;
        public bool HasPermission(string permission) => true;
        public bool IsInRole(string role) => string.Equals(role, RoleConstants.Admin, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class TestManagerUser(Guid employeeId) : ICurrentUser
    {
        public Guid? UserId => Guid.NewGuid();
        public Guid? EmployeeId => employeeId;
        public string? Email => "manager@finora.local";
        public IReadOnlyList<string> Roles => [RoleConstants.Manager];
        public IReadOnlyList<string> Permissions => PermissionConstants.All;
        public bool IsAuthenticated => true;
        public bool MustChangePassword => false;
        public bool HasPermission(string permission) => true;
        public bool IsInRole(string role) => string.Equals(role, RoleConstants.Manager, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class FakeReportRepository : IReportRepository
    {
        public IReadOnlyList<LedgerSourceTotal> Ledger { get; init; } = [];
        public IReadOnlyList<AccountTotalRow> Accounts { get; init; } = [];
        public IReadOnlyList<CashMovementRow> Cash { get; init; } = [];
        public IReadOnlyList<InvoiceAttribution> Invoices { get; init; } = [];
        public IReadOnlyList<InvoiceServiceShare> Shares { get; init; } = [];
        public IReadOnlyList<ExpenseAttribution> Expenses { get; init; } = [];
        public CollectionFigures Collection { get; init; } = new(0m, 0m);
        public IReadOnlyList<ReceivableInvoiceRow> OpenInvoices { get; init; } = [];
        public decimal ReceivableBalance { get; init; }
        public OperationalSnapshot FilteredSnapshot { get; init; } = new(0, 0, 0, 0, 0);
        public IReadOnlyList<WorkloadRow> Workload { get; init; } = [];
        public EmployeePerformanceRow? EmployeePerformance { get; init; }
        public Guid? LastPerformanceManagerId { get; private set; }
        public Guid? LastPerformanceEmployeeId { get; private set; }
        public DateOnly? LastPerformanceFrom { get; private set; }
        public DateOnly? LastPerformanceTo { get; private set; }

        public Task<IReadOnlyList<ReceivableInvoiceRow>> GetOpenInvoicesAsync(
            DateOnly asOf, Guid? clientId, CancellationToken cancellationToken = default)
            => Task.FromResult(OpenInvoices);

        public Task<decimal> GetAccountBalanceAsync(
            string accountCode, DateOnly asOf, CancellationToken cancellationToken = default)
            => Task.FromResult(ReceivableBalance);

        public Task<OperationalSnapshot> GetOperationalSnapshotAsync(
            DateOnly from, DateOnly to, DateTime nowUtc, Guid? managerId, Guid? employeeId,
            CancellationToken cancellationToken = default)
            => Task.FromResult(FilteredSnapshot);

        public Task<IReadOnlyList<WorkloadRow>> GetWorkloadAsync(
            Guid? managerId, Guid? employeeId, DateTime nowUtc, CancellationToken cancellationToken = default)
            => Task.FromResult(Workload);

        public Task<IReadOnlyList<LedgerSourceTotal>> GetLedgerSourceTotalsAsync(
            DateOnly from, DateOnly to, string accountType, CancellationToken cancellationToken = default)
            => Task.FromResult(Ledger);

        public Task<IReadOnlyList<AccountTotalRow>> GetAccountTotalsAsync(
            DateOnly? from, DateOnly to, string? accountType, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<AccountTotalRow>>(
                Accounts.Where(account => accountType is null || account.Type == accountType).ToList());

        public Task<IReadOnlyList<CashMovementRow>> GetCashMovementsAsync(
            DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
            => Task.FromResult(Cash);

        public Task<IReadOnlyList<InvoiceAttribution>> GetInvoiceAttributionsAsync(
            IReadOnlyCollection<Guid> invoiceIds, CancellationToken cancellationToken = default)
            => Task.FromResult(Invoices);

        public Task<IReadOnlyList<InvoiceServiceShare>> GetInvoiceServiceSharesAsync(
            IReadOnlyCollection<Guid> invoiceIds, CancellationToken cancellationToken = default)
            => Task.FromResult(Shares);

        public Task<IReadOnlyList<ExpenseAttribution>> GetExpenseAttributionsAsync(
            IReadOnlyCollection<Guid> expenseIds, CancellationToken cancellationToken = default)
            => Task.FromResult(Expenses);

        public Task<CollectionFigures> GetCollectionFiguresAsync(
            DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
            => Task.FromResult(Collection);

        public Task<EmployeePerformanceRow?> GetEmployeePerformanceAsync(
            Guid managerId, Guid employeeId, DateOnly from, DateOnly to,
            CancellationToken cancellationToken = default)
        {
            LastPerformanceManagerId = managerId;
            LastPerformanceEmployeeId = employeeId;
            LastPerformanceFrom = from;
            LastPerformanceTo = to;
            return Task.FromResult(EmployeePerformance);
        }
    }
}
