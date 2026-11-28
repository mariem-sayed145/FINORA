using System.Globalization;
using System.Text.Json;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.DTOs.Accounting;
using ERP.Application.Repositories.Accounting;
using ERP.Application.Repositories.Audit;
using ERP.Application.Services.Implementations.Accounting;
using ERP.Domain.Entities.Accounting;
using ERP.Domain.Entities.Audit;
using FluentAssertions;
using Moq;
using static ERP.UnitTests.JournalTestData;

namespace ERP.UnitTests;

public class JournalEntryServicesTests
{
    private readonly Mock<IJournalEntryRepository> _repository = new();
    private readonly Mock<IAuditLogRepository> _audit = new();
    private readonly List<AuditLog> _audits = [];
    private readonly PassThroughIdempotency _idempotency = new();
    private readonly JournalEntryServices _service;

    public JournalEntryServicesTests()
    {
        _audit.Setup(a => a.AddAsync(It.IsAny<AuditLog>(), It.IsAny<CancellationToken>()))
            .Callback<AuditLog, CancellationToken>((log, _) => _audits.Add(log))
            .Returns(Task.CompletedTask);

        _repository.Setup(r => r.GetNextEntryNumberAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync("JE-000007");

        _service = new JournalEntryServices(_repository.Object, _audit.Object, new FixedTimeProvider(Now), _idempotency);
    }

    private static JournalLineInputDto Input(Account account, decimal debit, decimal credit) =>
        new() { AccountId = account.Id, Debit = debit, Credit = credit };

    private void KnownAccounts(params Account[] accounts) =>
        _repository.Setup(r => r.GetAccountsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<Guid> ids, CancellationToken _) =>
                (IReadOnlyList<Account>)accounts.Where(account => ids.Contains(account.Id)).ToList());

    private JournalEntry Tracked(JournalEntry? entry = null)
    {
        entry ??= NewDraft();
        _repository.Setup(r => r.GetWithLinesForUpdateAsync(entry.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entry);
        _repository.Setup(r => r.GetWithLinesAsync(entry.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entry);
        return entry;
    }

    // ---- Create (E153) ----

    [Fact]
    public async Task Create_saves_a_numbered_manual_draft_with_numbered_lines_and_an_audit_record()
    {
        var cash = NewAccount("1100");
        var revenue = NewAccount("4100");
        KnownAccounts(cash, revenue);

        JournalEntry? saved = null;
        _repository.Setup(r => r.AddAsync(It.IsAny<JournalEntry>(), It.IsAny<CancellationToken>()))
            .Callback<JournalEntry, CancellationToken>((entry, _) => saved = entry)
            .Returns(Task.CompletedTask);
        _repository.Setup(r => r.GetWithLinesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => saved);

        var result = await _service.CreateAsync(new CreateJournalEntryDto
        {
            EntryDate = new DateOnly(2026, 11, 9),
            Reference = "  ADJ-001 ",
            Description = "Manual adjustment",
            Lines = [Input(cash, 500m, 0m), Input(revenue, 0m, 500m)]
        });

        result.IsSuccess.Should().BeTrue();
        saved.Should().NotBeNull();
        saved!.EntryNumber.Should().Be("JE-000007");
        saved.Status.Should().Be("Draft");
        saved.SourceType.Should().Be("Manual");
        saved.SourceId.Should().BeNull();
        saved.Reference.Should().Be("ADJ-001");
        saved.Lines.Select(l => l.LineNumber).Should().Equal(1, 2);

        result.Data!.IsBalanced.Should().BeTrue();
        result.Data.TotalDebit.Should().Be(500m);

        _audits.Should().ContainSingle(a => a.Action == "JournalEntryCreated" && a.EntityId == saved.Id.ToString());
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Create_allows_an_unbalanced_draft_and_reports_the_difference()
    {
        var cash = NewAccount("1100");
        var revenue = NewAccount("4100");
        KnownAccounts(cash, revenue);

        JournalEntry? saved = null;
        _repository.Setup(r => r.AddAsync(It.IsAny<JournalEntry>(), It.IsAny<CancellationToken>()))
            .Callback<JournalEntry, CancellationToken>((entry, _) => saved = entry)
            .Returns(Task.CompletedTask);
        _repository.Setup(r => r.GetWithLinesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => saved);

        var result = await _service.CreateAsync(new CreateJournalEntryDto
        {
            EntryDate = new DateOnly(2026, 11, 9),
            Lines = [Input(cash, 500m, 0m), Input(revenue, 0m, 400m)]
        });

        result.IsSuccess.Should().BeTrue();
        result.Data!.IsBalanced.Should().BeFalse();
        result.Data.Difference.Should().Be(100m);
    }

    [Theory]
    [InlineData("status")]
    [InlineData("entryNumber")]
    [InlineData("SourceType")]
    [InlineData("sourceId")]
    public async Task Create_refuses_fields_the_server_decides(string field)
    {
        var cash = NewAccount("1100");
        var revenue = NewAccount("4100");
        KnownAccounts(cash, revenue);

        var result = await _service.CreateAsync(new CreateJournalEntryDto
        {
            EntryDate = new DateOnly(2026, 11, 9),
            Lines = [Input(cash, 500m, 0m), Input(revenue, 0m, 500m)],
            ExtraProperties = new Dictionary<string, JsonElement>
            {
                [field] = JsonDocument.Parse("\"Posted\"").RootElement.Clone()
            }
        });

        result.Error.Should().Be(JournalEntryErrors.FieldNotAllowed);
        _repository.Verify(r => r.AddAsync(It.IsAny<JournalEntry>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_ignores_unknown_fields_that_are_harmless()
    {
        var cash = NewAccount("1100");
        var revenue = NewAccount("4100");
        KnownAccounts(cash, revenue);
        _repository.Setup(r => r.GetWithLinesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewDraft());

        var result = await _service.CreateAsync(new CreateJournalEntryDto
        {
            EntryDate = new DateOnly(2026, 11, 9),
            Lines = [Input(cash, 500m, 0m), Input(revenue, 0m, 500m)],
            ExtraProperties = new Dictionary<string, JsonElement>
            {
                ["notes"] = JsonDocument.Parse("\"hello\"").RootElement.Clone()
            }
        });

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Create_needs_an_entry_date()
    {
        var result = await _service.CreateAsync(new CreateJournalEntryDto { Lines = [] });

        result.Error.Should().Be(JournalEntryErrors.EntryDateRequired);
    }

    [Fact]
    public async Task Create_needs_at_least_two_lines()
    {
        var cash = NewAccount("1100");
        KnownAccounts(cash);

        var result = await _service.CreateAsync(new CreateJournalEntryDto
        {
            EntryDate = new DateOnly(2026, 11, 9),
            Lines = [Input(cash, 500m, 0m)]
        });

        result.Error.Should().Be(JournalEntryErrors.TooFewLines);
    }

    [Theory]
    [InlineData("0", "0")]          // neither side
    [InlineData("10", "10")]        // both sides
    [InlineData("-5", "0")]         // negative debit
    [InlineData("0", "-1")]         // negative credit
    [InlineData("1.23456", "0")]    // more than 4 decimals
    [InlineData("1000000000000000", "0")] // does not fit the column
    public async Task Create_rejects_an_invalid_line(string debit, string credit)
    {
        var cash = NewAccount("1100");
        var revenue = NewAccount("4100");
        KnownAccounts(cash, revenue);

        var result = await _service.CreateAsync(new CreateJournalEntryDto
        {
            EntryDate = new DateOnly(2026, 11, 9),
            Lines =
            [
                Input(cash, decimal.Parse(debit, CultureInfo.InvariantCulture), decimal.Parse(credit, CultureInfo.InvariantCulture)),
                Input(revenue, 0m, 500m)
            ]
        });

        result.Error.Should().Be(JournalEntryErrors.InvalidLine);
    }

    [Fact]
    public async Task Create_rejects_an_unknown_and_an_inactive_account()
    {
        var cash = NewAccount("1100");
        var inactive = NewAccount("4100", isActive: false);
        var unknown = NewAccount("9999");
        KnownAccounts(cash, inactive);

        var withUnknown = await _service.CreateAsync(new CreateJournalEntryDto
        {
            EntryDate = new DateOnly(2026, 11, 9),
            Lines = [Input(cash, 500m, 0m), Input(unknown, 0m, 500m)]
        });
        var withInactive = await _service.CreateAsync(new CreateJournalEntryDto
        {
            EntryDate = new DateOnly(2026, 11, 9),
            Lines = [Input(cash, 500m, 0m), Input(inactive, 0m, 500m)]
        });

        withUnknown.Error.Should().Be(JournalEntryErrors.AccountNotFound);
        withInactive.Error.Should().Be(JournalEntryErrors.AccountInactive);
    }

    // ---- Update (E155) ----

    [Fact]
    public async Task Update_changes_the_header_and_moves_the_row_version()
    {
        var entry = Tracked();

        var result = await _service.UpdateAsync(entry.Id, new UpdateJournalEntryDto
        {
            EntryDate = new DateOnly(2026, 11, 10),
            Reference = "REF-2",
            Description = null,
            Version = CurrentVersion
        });

        result.IsSuccess.Should().BeTrue();
        entry.EntryDate.Should().Be(new DateOnly(2026, 11, 10));
        entry.Reference.Should().Be("REF-2");
        entry.Description.Should().BeNull();
        entry.UpdatedAt.Should().Be(Now.UtcDateTime);
        entry.Lines.Should().HaveCount(2);
        _repository.Verify(r => r.SetOriginalRowVersion(entry, It.IsAny<byte[]>()), Times.Once);
        _repository.Verify(r => r.RemoveLine(It.IsAny<JournalEntryLine>()), Times.Never);
        _audits.Should().ContainSingle(a => a.Action == "JournalEntryUpdated");
    }

    [Fact]
    public async Task Update_replaces_all_lines_when_lines_are_sent()
    {
        var entry = Tracked();
        var cash = NewAccount("1100");
        var expense = NewAccount("5100");
        KnownAccounts(cash, expense);

        var added = new List<JournalEntryLine>();
        _repository.Setup(r => r.AddLine(It.IsAny<JournalEntryLine>())).Callback<JournalEntryLine>(added.Add);

        var result = await _service.UpdateAsync(entry.Id, new UpdateJournalEntryDto
        {
            EntryDate = new DateOnly(2026, 11, 9),
            Lines = [Input(expense, 70m, 0m), Input(cash, 0m, 70m)],
            Version = CurrentVersion
        });

        result.IsSuccess.Should().BeTrue();
        _repository.Verify(r => r.RemoveLine(It.IsAny<JournalEntryLine>()), Times.Exactly(2));
        added.Select(l => l.LineNumber).Should().Equal(1, 2);
        added.Select(l => l.Debit).Should().Equal(70m, 0m);
        added.Should().OnlyContain(l => l.JournalEntryId == entry.Id);
    }

    [Fact]
    public async Task Update_refuses_fewer_than_two_replacement_lines()
    {
        var entry = Tracked();
        var cash = NewAccount("1100");
        KnownAccounts(cash);

        var result = await _service.UpdateAsync(entry.Id, new UpdateJournalEntryDto
        {
            EntryDate = new DateOnly(2026, 11, 9),
            Lines = [Input(cash, 70m, 0m)],
            Version = CurrentVersion
        });

        result.Error.Should().Be(JournalEntryErrors.TooFewLines);
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("Posted")]
    [InlineData("Reversed")]
    public async Task Update_refuses_an_entry_that_is_not_a_draft(string status)
    {
        var entry = Tracked(NewDraft(status));

        var result = await _service.UpdateAsync(entry.Id, new UpdateJournalEntryDto
        {
            EntryDate = new DateOnly(2026, 11, 9),
            Version = CurrentVersion
        });

        result.Error.Should().Be(JournalEntryErrors.NotDraft);
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Update_checks_the_version_and_the_entry()
    {
        var entry = Tracked();
        var update = new UpdateJournalEntryDto { EntryDate = new DateOnly(2026, 11, 9), Version = StaleVersion };

        (await _service.UpdateAsync(entry.Id, update)).Error.Should().Be(JournalEntryErrors.VersionConflict);
        (await _service.UpdateAsync(entry.Id,
                new UpdateJournalEntryDto { EntryDate = new DateOnly(2026, 11, 9), Version = "###" }))
            .Error.Should().Be(JournalEntryErrors.InvalidVersion);
        (await _service.UpdateAsync(Guid.NewGuid(), update)).Error.Should().Be(JournalEntryErrors.NotFound);
    }

    [Fact]
    public async Task Update_reports_a_conflict_when_the_save_loses_a_race()
    {
        var entry = Tracked();
        _repository.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ERP.Application.Common.Exceptions.ConcurrencyConflictException("race", new Exception()));

        var result = await _service.UpdateAsync(entry.Id, new UpdateJournalEntryDto
        {
            EntryDate = new DateOnly(2026, 11, 9),
            Version = CurrentVersion
        });

        result.Error.Should().Be(JournalEntryErrors.VersionConflict);
    }

    [Fact]
    public async Task Update_refuses_fields_the_server_decides()
    {
        var entry = Tracked();

        var result = await _service.UpdateAsync(entry.Id, new UpdateJournalEntryDto
        {
            EntryDate = new DateOnly(2026, 11, 9),
            Version = CurrentVersion,
            ExtraProperties = new Dictionary<string, JsonElement>
            {
                ["status"] = JsonDocument.Parse("\"Posted\"").RootElement.Clone()
            }
        });

        result.Error.Should().Be(JournalEntryErrors.FieldNotAllowed);
        entry.Status.Should().Be("Draft");
    }

    // ---- Delete (E156) ----

    [Fact]
    public async Task Delete_removes_a_draft_with_its_lines_and_leaves_an_audit_record()
    {
        var entry = Tracked();

        var result = await _service.DeleteAsync(entry.Id, CurrentVersion);

        result.IsSuccess.Should().BeTrue();
        _repository.Verify(r => r.RemoveWithLines(entry), Times.Once);
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _audits.Should().ContainSingle(a => a.Action == "JournalEntryDeleted" && a.OldValues != null);
    }

    [Theory]
    [InlineData("Posted")]
    [InlineData("Reversed")]
    public async Task Delete_never_removes_a_posted_or_reversed_entry(string status)
    {
        var entry = Tracked(NewDraft(status));

        var result = await _service.DeleteAsync(entry.Id, CurrentVersion);

        result.Error.Should().Be(JournalEntryErrors.NotDraft);
        _repository.Verify(r => r.RemoveWithLines(It.IsAny<JournalEntry>()), Times.Never);
    }

    [Fact]
    public async Task Delete_refuses_a_draft_that_belongs_to_a_business_transaction()
    {
        var entry = Tracked(NewDraft(sourceType: "Invoice"));

        var result = await _service.DeleteAsync(entry.Id, CurrentVersion);

        result.Error.Should().Be(JournalEntryErrors.SystemGenerated);
        _repository.Verify(r => r.RemoveWithLines(It.IsAny<JournalEntry>()), Times.Never);
    }

    [Fact]
    public async Task Delete_checks_the_version_and_the_entry()
    {
        var entry = Tracked();

        (await _service.DeleteAsync(entry.Id, null)).Error.Should().Be(JournalEntryErrors.InvalidVersion);
        (await _service.DeleteAsync(entry.Id, StaleVersion)).Error.Should().Be(JournalEntryErrors.VersionConflict);
        (await _service.DeleteAsync(Guid.NewGuid(), CurrentVersion)).Error.Should().Be(JournalEntryErrors.NotFound);
        _repository.Verify(r => r.RemoveWithLines(It.IsAny<JournalEntry>()), Times.Never);
    }

    // ---- Validate (E157) ----

    [Fact]
    public async Task Validate_accepts_a_balanced_draft()
    {
        var entry = Tracked();

        var result = await _service.ValidateAsync(entry.Id);

        result.IsSuccess.Should().BeTrue();
        result.Data!.IsValid.Should().BeTrue();
        result.Data.IsBalanced.Should().BeTrue();
        result.Data.Difference.Should().Be(0m);
        result.Data.Errors.Should().BeEmpty();
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Validate_reports_an_unbalanced_entry_with_the_difference()
    {
        var entry = NewDraft();
        entry.Lines.Last().Credit = 400m;
        Tracked(entry);

        var result = await _service.ValidateAsync(entry.Id);

        result.Data!.IsValid.Should().BeFalse();
        result.Data.IsBalanced.Should().BeFalse();
        result.Data.Difference.Should().Be(100m);
        result.Data.Errors.Should().ContainSingle(e => e.Code == JournalEntryErrors.Unbalanced);
    }

    [Fact]
    public async Task Validate_reports_too_few_lines_and_an_inactive_account_on_its_line()
    {
        var entry = NewDraft();
        entry.Lines.Remove(entry.Lines.Last());
        entry.Lines.First().Account.IsActive = false;
        Tracked(entry);

        var result = await _service.ValidateAsync(entry.Id);

        result.Data!.IsValid.Should().BeFalse();
        result.Data.Errors.Select(e => e.Code).Should().Contain(
            new[] { JournalEntryErrors.TooFewLines, JournalEntryErrors.AccountInactive, JournalEntryErrors.Unbalanced });
        result.Data.Errors.Single(e => e.Code == JournalEntryErrors.AccountInactive).LineNumber.Should().Be(1);
    }

    [Fact]
    public async Task Validate_says_a_posted_entry_cannot_be_posted_again()
    {
        var entry = Tracked(NewDraft("Posted"));

        var result = await _service.ValidateAsync(entry.Id);

        result.Data!.IsValid.Should().BeFalse();
        result.Data.Errors.Should().ContainSingle(e => e.Code == JournalEntryErrors.NotDraft);
    }

    [Fact]
    public async Task Validate_returns_not_found_for_an_unknown_entry()
    {
        (await _service.ValidateAsync(Guid.NewGuid())).Error.Should().Be(JournalEntryErrors.NotFound);
    }

    // ---- Source (E164) ----

    [Fact]
    public async Task Source_of_a_manual_entry_is_its_own_reference_and_has_no_link()
    {
        var entry = NewDraft();
        entry.Reference = "ADJ-001";
        _repository.Setup(r => r.GetByIdAsync(entry.Id, It.IsAny<CancellationToken>())).ReturnsAsync(entry);

        var result = await _service.GetSourceAsync(entry.Id);

        result.Data!.SourceType.Should().Be("Manual");
        result.Data.DisplayReference.Should().Be("ADJ-001");
        result.Data.Link.Should().BeNull();
    }

    [Fact]
    public async Task Source_of_an_invoice_entry_shows_the_invoice_number_and_a_link()
    {
        var entry = NewDraft(sourceType: "Invoice");
        entry.SourceId = Guid.NewGuid();
        _repository.Setup(r => r.GetByIdAsync(entry.Id, It.IsAny<CancellationToken>())).ReturnsAsync(entry);
        _repository.Setup(r => r.GetSourceDisplayReferenceAsync("Invoice", entry.SourceId.Value, It.IsAny<CancellationToken>()))
            .ReturnsAsync("INV-2026-0042");

        var result = await _service.GetSourceAsync(entry.Id);

        result.Data!.DisplayReference.Should().Be("INV-2026-0042");
        result.Data.Link.Should().NotBeNull();
        result.Data.Link!.Resource.Should().Be("invoices");
        result.Data.Link.Id.Should().Be(entry.SourceId.Value);
    }

    [Fact]
    public async Task Source_falls_back_to_the_id_when_the_source_record_is_gone()
    {
        var entry = NewDraft(sourceType: "Payment");
        entry.SourceId = Guid.NewGuid();
        _repository.Setup(r => r.GetByIdAsync(entry.Id, It.IsAny<CancellationToken>())).ReturnsAsync(entry);

        var result = await _service.GetSourceAsync(entry.Id);

        result.Data!.DisplayReference.Should().Be(entry.SourceId.Value.ToString());
        result.Data.Link!.Resource.Should().Be("payments");
    }

    [Fact]
    public async Task Source_returns_not_found_for_an_unknown_entry()
    {
        (await _service.GetSourceAsync(Guid.NewGuid())).Error.Should().Be(JournalEntryErrors.NotFound);
    }

    // ---- List (E152) ----

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task List_rejects_bad_paging(int page, int pageSize)
    {
        var result = await _service.GetAllAsync(new GetJournalEntriesQueryDto { Page = page, PageSize = pageSize });

        result.Error.Should().Be(JournalEntryErrors.InvalidPaging);
    }

    [Fact]
    public async Task List_rejects_unknown_sort_status_source_and_a_reversed_period()
    {
        (await _service.GetAllAsync(new GetJournalEntriesQueryDto { SortBy = "total" }))
            .Error.Should().Be(JournalEntryErrors.InvalidSort);
        (await _service.GetAllAsync(new GetJournalEntriesQueryDto { SortDirection = "up" }))
            .Error.Should().Be(JournalEntryErrors.InvalidSort);
        (await _service.GetAllAsync(new GetJournalEntriesQueryDto { Status = "Cancelled" }))
            .Error.Should().Be(JournalEntryErrors.InvalidStatus);
        (await _service.GetAllAsync(new GetJournalEntriesQueryDto { SourceType = "Salary" }))
            .Error.Should().Be(JournalEntryErrors.InvalidSourceType);
        (await _service.GetAllAsync(new GetJournalEntriesQueryDto
            { From = new DateOnly(2026, 11, 10), To = new DateOnly(2026, 11, 1) }))
            .Error.Should().Be(JournalEntryErrors.InvalidPeriod);
    }

    [Fact]
    public async Task List_passes_a_normalised_filter_and_maps_the_rows()
    {
        JournalEntryFilter? seen = null;
        var rowId = Guid.NewGuid();
        _repository.Setup(r => r.GetSummariesAsync(It.IsAny<JournalEntryFilter>(), It.IsAny<CancellationToken>()))
            .Callback<JournalEntryFilter, CancellationToken>((filter, _) => seen = filter)
            .ReturnsAsync(new PaginatedList<JournalEntrySummaryRow>(
                [
                    new JournalEntrySummaryRow(
                        rowId, "JE-000001", new DateOnly(2026, 11, 9), "REF", null, "Posted", "Invoice", null,
                        500m, 500m, 2, null, null, RowVersion)
                ],
                7, 2, 5));

        var result = await _service.GetAllAsync(new GetJournalEntriesQueryDto
        {
            Status = "posted",
            SourceType = "invoice",
            SortBy = "ENTRYNUMBER",
            SortDirection = "DESC",
            Search = "  rent ",
            Page = 2,
            PageSize = 5
        });

        result.IsSuccess.Should().BeTrue();
        seen.Should().NotBeNull();
        seen!.Status.Should().Be("Posted");
        seen.SourceType.Should().Be("Invoice");
        seen.SortBy.Should().Be("entryNumber");
        seen.Descending.Should().BeTrue();
        seen.Search.Should().Be("rent");

        result.Data!.TotalCount.Should().Be(7);
        result.Data.TotalPages.Should().Be(2);
        var row = result.Data.Items.Single();
        row.Id.Should().Be(rowId);
        row.IsBalanced.Should().BeTrue();
        row.LineCount.Should().Be(2);
        row.Version.Should().Be(CurrentVersion);
    }

    // ---- Read (E154) ----

    [Fact]
    public async Task GetById_returns_the_entry_with_ordered_lines_and_the_reversal_links()
    {
        var entry = NewDraft("Reversed");
        var reversal = new JournalEntry { EntryNumber = "JE-000002", Status = "Posted" };
        entry.Reversals.Add(reversal);
        entry.Lines.First().LineNumber = 2;
        entry.Lines.Last().LineNumber = 1;
        _repository.Setup(r => r.GetWithLinesAsync(entry.Id, It.IsAny<CancellationToken>())).ReturnsAsync(entry);

        var result = await _service.GetByIdAsync(entry.Id);

        result.Data!.Lines.Select(l => l.LineNumber).Should().Equal(1, 2);
        result.Data.Lines.Select(l => l.AccountCode).Should().Equal("4100", "1100");
        result.Data.ReversedByEntryId.Should().Be(reversal.Id);
        result.Data.ReversesEntryId.Should().BeNull();
        result.Data.Version.Should().Be(CurrentVersion);
    }

    [Fact]
    public async Task GetById_returns_not_found_for_an_unknown_entry()
    {
        (await _service.GetByIdAsync(Guid.NewGuid())).Error.Should().Be(JournalEntryErrors.NotFound);
    }
}
