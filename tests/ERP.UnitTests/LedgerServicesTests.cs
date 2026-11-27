using ERP.Application.Common.Errors;
using ERP.Application.DTOs.Accounting;
using ERP.Application.Repositories.Accounting;
using ERP.Application.Repositories.Reports;
using ERP.Application.Services.Implementations.Accounting;
using FluentAssertions;
using Moq;
using static ERP.UnitTests.JournalTestData;

namespace ERP.UnitTests;

/// <summary>Ledger, account balances and reconciliation (E165, E166, E167, E169).</summary>
public class LedgerServicesTests
{
    private static readonly Guid AccountId = Guid.NewGuid();
    private static readonly DateOnly From = new(2026, 11, 1);
    private static readonly DateOnly To = new(2026, 11, 30);

    private readonly Mock<ILedgerRepository> _repository = new();
    private readonly Mock<IReportRepository> _reports = new();
    private readonly LedgerServices _service;
    private readonly ReconciliationServices _reconciliation;

    public LedgerServicesTests()
    {
        var clock = new FixedTimeProvider(Now);
        _service = new LedgerServices(_repository.Object, clock);
        _reconciliation = new ReconciliationServices(_repository.Object, _reports.Object, clock);
    }

    private static LedgerLineRow Row(string number, int day, decimal debit, decimal credit, string source = "Manual") =>
        new(Guid.NewGuid(), number, new DateOnly(2026, 11, day), 1, Guid.NewGuid(), debit, credit, null, source, null);

    private void KnownAccount(decimal opening, params LedgerLineRow[] lines)
    {
        _repository.Setup(r => r.GetAccountAsync(AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LedgerAccountRow(AccountId, "1200", "Accounts Receivable", "Asset"));
        _repository.Setup(r => r.GetNetBeforeAsync(AccountId, From, It.IsAny<CancellationToken>()))
            .ReturnsAsync(opening);
        _repository.Setup(r => r.GetLinesAsync(AccountId, From, To, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lines);
    }

    private static GetLedgerQueryDto Query(
        string? sourceType = null,
        int page = 1,
        int pageSize = 20,
        string direction = "asc") =>
        new() { From = From, To = To, SourceType = sourceType, Page = page, PageSize = pageSize, SortDirection = direction };

    // ---- Ledger (E165) ----

    [Fact]
    public async Task Ledger_carries_the_running_balance_and_totals_from_the_opening_balance()
    {
        KnownAccount(1000m,
            Row("JE-1", 2, 500m, 0m, "Invoice"),
            Row("JE-2", 5, 0m, 200m),
            Row("JE-3", 9, 300m, 0m, "Invoice"));

        var result = await _service.GetLedgerAsync(AccountId, Query());

        result.IsSuccess.Should().BeTrue();
        var ledger = result.Data!;
        ledger.AccountCode.Should().Be("1200");
        ledger.OpeningBalance.Should().Be(1000m);
        ledger.TotalDebit.Should().Be(800m);
        ledger.TotalCredit.Should().Be(200m);
        ledger.ClosingBalance.Should().Be(1600m);
        ledger.Lines.Select(l => l.RunningBalance).Should().Equal(1500m, 1300m, 1600m);
        ledger.TotalCount.Should().Be(3);
    }

    [Fact]
    public async Task Ledger_source_filter_changes_the_list_but_not_the_balances()
    {
        KnownAccount(0m,
            Row("JE-1", 2, 500m, 0m, "Invoice"),
            Row("JE-2", 5, 0m, 200m),
            Row("JE-3", 9, 300m, 0m, "Invoice"));

        var ledger = (await _service.GetLedgerAsync(AccountId, Query("invoice"))).Data!;

        ledger.Lines.Select(l => l.EntryNumber).Should().Equal("JE-1", "JE-3");
        ledger.Lines.Select(l => l.RunningBalance).Should().Equal(500m, 600m);
        ledger.TotalCount.Should().Be(2);
        ledger.ClosingBalance.Should().Be(600m);
    }

    [Fact]
    public async Task Ledger_shows_newest_first_when_sorted_descending()
    {
        KnownAccount(0m, Row("JE-1", 2, 100m, 0m), Row("JE-2", 5, 100m, 0m));

        var ledger = (await _service.GetLedgerAsync(AccountId, Query(direction: "desc"))).Data!;

        ledger.Lines.Select(l => l.EntryNumber).Should().Equal("JE-2", "JE-1");
        ledger.Lines.Select(l => l.RunningBalance).Should().Equal(200m, 100m);
    }

    [Fact]
    public async Task Ledger_pages_the_lines_and_keeps_the_running_balance_across_pages()
    {
        KnownAccount(0m, Row("JE-1", 1, 10m, 0m), Row("JE-2", 2, 10m, 0m), Row("JE-3", 3, 10m, 0m));

        var second = (await _service.GetLedgerAsync(AccountId, Query(page: 2, pageSize: 2))).Data!;

        second.Lines.Should().ContainSingle();
        second.Lines[0].RunningBalance.Should().Be(30m);
        second.TotalCount.Should().Be(3);
        second.TotalPages.Should().Be(2);
        second.TotalDebit.Should().Be(30m);
    }

    [Fact]
    public async Task Ledger_requires_the_period()
    {
        var result = await _service.GetLedgerAsync(AccountId, new GetLedgerQueryDto { From = From });

        result.Error.Should().Be(LedgerErrors.PeriodRequired);
    }

    [Fact]
    public async Task Ledger_rejects_a_period_that_ends_before_it_starts()
    {
        var result = await _service.GetLedgerAsync(AccountId, new GetLedgerQueryDto { From = To, To = From });

        result.Error.Should().Be(LedgerErrors.InvalidPeriod);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task Ledger_rejects_bad_paging(int page, int pageSize)
    {
        var result = await _service.GetLedgerAsync(AccountId, Query(page: page, pageSize: pageSize));

        result.Error.Should().Be(LedgerErrors.InvalidPaging);
    }

    [Fact]
    public async Task Ledger_rejects_an_unknown_source_type_and_an_unknown_direction()
    {
        (await _service.GetLedgerAsync(AccountId, Query("Banana"))).Error.Should().Be(LedgerErrors.InvalidSourceType);
        (await _service.GetLedgerAsync(AccountId, Query(direction: "sideways"))).Error.Should().Be(LedgerErrors.InvalidSort);
    }

    [Fact]
    public async Task Ledger_returns_not_found_for_an_unknown_account()
    {
        var result = await _service.GetLedgerAsync(Guid.NewGuid(), Query());

        result.Error.Should().Be(LedgerErrors.AccountNotFound);
    }

    // ---- Balances (E166, E167) ----

    private static AccountBalanceRow Balance(string code, string type, decimal debit, decimal credit) =>
        new(Guid.NewGuid(), code, "Account " + code, type, debit, credit);

    private void Balances(params AccountBalanceRow[] rows) =>
        _repository.Setup(r => r.GetBalancesAsync(
                It.IsAny<DateOnly>(), It.IsAny<string?>(), It.IsAny<bool?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(rows);

    [Fact]
    public async Task Balances_show_the_size_and_side_and_hide_zero_accounts_by_default()
    {
        Balances(
            Balance("1100", "Asset", 800m, 300m),
            Balance("4100", "Revenue", 0m, 500m),
            Balance("5100", "Expense", 0m, 0m),
            Balance("2100", "Liability", 400m, 400m));

        var page = (await _service.GetBalancesAsync(new GetAccountBalancesQueryDto())).Data!;

        page.Items.Select(b => b.Code).Should().Equal("1100", "4100");
        page.Items[0].Balance.Should().Be(500m);
        page.Items[0].BalanceSide.Should().Be("Debit");
        page.Items[1].Balance.Should().Be(500m);
        page.Items[1].BalanceSide.Should().Be("Credit");
        page.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Balances_can_include_zero_accounts_and_give_them_their_normal_side()
    {
        Balances(Balance("1100", "Asset", 0m, 0m), Balance("4100", "Revenue", 0m, 0m));

        var page = (await _service.GetBalancesAsync(new GetAccountBalancesQueryDto { IncludeZeroBalances = true })).Data!;

        page.Items.Select(b => b.BalanceSide).Should().Equal("Debit", "Credit");
    }

    [Fact]
    public async Task Balances_use_today_when_no_date_is_sent()
    {
        Balances();

        await _service.GetBalancesAsync(new GetAccountBalancesQueryDto());

        _repository.Verify(r => r.GetBalancesAsync(
            new DateOnly(2026, 11, 9), null, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Balances_sort_by_balance_with_the_biggest_first_by_default()
    {
        Balances(Balance("1100", "Asset", 100m, 0m), Balance("1200", "Asset", 900m, 0m), Balance("1300", "Asset", 500m, 0m));

        var page = (await _service.GetBalancesAsync(new GetAccountBalancesQueryDto { SortBy = "balance" })).Data!;

        page.Items.Select(b => b.Code).Should().Equal("1200", "1300", "1100");
    }

    [Fact]
    public async Task Balances_are_paged()
    {
        Balances(
            Balance("1100", "Asset", 1m, 0m),
            Balance("1200", "Asset", 1m, 0m),
            Balance("1300", "Asset", 1m, 0m));

        var page = (await _service.GetBalancesAsync(new GetAccountBalancesQueryDto { Page = 2, PageSize = 2 })).Data!;

        page.Items.Select(b => b.Code).Should().Equal("1300");
        page.TotalCount.Should().Be(3);
    }

    [Fact]
    public async Task Balances_reject_bad_input()
    {
        (await _service.GetBalancesAsync(new GetAccountBalancesQueryDto { SortBy = "nope" })).Error
            .Should().Be(LedgerErrors.InvalidSort);
        (await _service.GetBalancesAsync(new GetAccountBalancesQueryDto { Type = "Banana" })).Error
            .Should().Be(LedgerErrors.InvalidAccountType);
        (await _service.GetBalancesAsync(new GetAccountBalancesQueryDto { PageSize = 0 })).Error
            .Should().Be(LedgerErrors.InvalidPaging);
    }

    [Fact]
    public async Task One_balance_is_returned_for_the_requested_date()
    {
        var row = Balance("1100", "Asset", 700m, 200m);
        _repository.Setup(r => r.GetBalanceAsync(row.AccountId, new DateOnly(2026, 10, 31), It.IsAny<CancellationToken>()))
            .ReturnsAsync(row);

        var result = await _service.GetBalanceAsync(
            row.AccountId, new GetAccountBalanceQueryDto { AsOfDate = new DateOnly(2026, 10, 31) });

        result.Data!.Balance.Should().Be(500m);
        result.Data.AsOfDate.Should().Be(new DateOnly(2026, 10, 31));
    }

    [Fact]
    public async Task One_balance_returns_not_found_for_an_unknown_account()
    {
        var result = await _service.GetBalanceAsync(Guid.NewGuid(), new GetAccountBalanceQueryDto());

        result.Error.Should().Be(LedgerErrors.AccountNotFound);
    }

    // ---- Reconciliation (E169) ----

    private static ReceivableInvoiceRow Invoice(decimal total, decimal paid) =>
        new(Guid.NewGuid(), "INV", Guid.NewGuid(), "Client", new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31), total, paid);

    private void Reconcilable(decimal ledgerBalance, params ReceivableInvoiceRow[] invoices)
    {
        _repository.Setup(r => r.ActiveAccountExistsAsync("1200", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _reports.Setup(r => r.GetOpenInvoicesAsync(It.IsAny<DateOnly>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invoices);
        _reports.Setup(r => r.GetAccountBalanceAsync("1200", It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ledgerBalance);
    }

    [Fact]
    public async Task Reconciliation_matches_when_open_invoices_equal_the_ledger()
    {
        Reconcilable(900m, Invoice(1000m, 400m), Invoice(500m, 200m));

        var result = await _reconciliation.ReconcileAsync(new GetReconciliationQueryDto());

        result.Data!.InvoiceOpenBalanceTotal.Should().Be(900m);
        result.Data.ReceivableLedgerBalance.Should().Be(900m);
        result.Data.Difference.Should().Be(0m);
        result.Data.IsReconciled.Should().BeTrue();
        result.Data.AsOfDate.Should().Be(new DateOnly(2026, 11, 9));
    }

    [Fact]
    public async Task Reconciliation_reports_the_difference_when_they_do_not_match()
    {
        Reconcilable(700m, Invoice(1000m, 100m));

        var result = await _reconciliation.ReconcileAsync(new GetReconciliationQueryDto());

        result.Data!.Difference.Should().Be(200m);
        result.Data.IsReconciled.Should().BeFalse();
    }

    [Fact]
    public async Task Reconciliation_fails_when_the_receivable_account_is_missing()
    {
        _repository.Setup(r => r.ActiveAccountExistsAsync("1200", It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var result = await _reconciliation.ReconcileAsync(new GetReconciliationQueryDto());

        result.Error.Should().Be(LedgerErrors.ReceivableMappingNotConfigured);
    }
}
