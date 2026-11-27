using ERP.Application.Common.Errors;
using ERP.Application.DTOs.Accounting;
using ERP.Application.Repositories.Accounting;
using ERP.Application.Services.Implementations.Accounting;
using ERP.Domain.Entities.Accounting;
using FluentAssertions;
using Moq;
using static ERP.UnitTests.JournalTestData;

namespace ERP.UnitTests;

public class JournalEntryLineServicesTests
{
    private readonly Mock<IJournalEntryRepository> _repository = new();
    private readonly JournalEntryLineServices _service;

    public JournalEntryLineServicesTests()
    {
        _service = new JournalEntryLineServices(_repository.Object, new FixedTimeProvider(Now));
    }

    private JournalEntry Tracked(JournalEntry? entry = null)
    {
        entry ??= NewDraft();
        _repository.Setup(r => r.GetWithLinesForUpdateAsync(entry.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entry);
        _repository.Setup(r => r.GetWithLinesAsync(entry.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entry);
        return entry;
    }

    private void KnownAccounts(params Account[] accounts) =>
        _repository.Setup(r => r.GetAccountsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<Guid> ids, CancellationToken _) =>
                (IReadOnlyList<Account>)accounts.Where(account => ids.Contains(account.Id)).ToList());

    // ---- E160 ----

    [Fact]
    public async Task GetLines_returns_the_lines_in_order()
    {
        var entry = NewDraft();
        entry.Lines.First().LineNumber = 2;
        entry.Lines.Last().LineNumber = 1;
        Tracked(entry);

        var result = await _service.GetLinesAsync(entry.Id);

        result.Data!.Select(l => l.LineNumber).Should().Equal(1, 2);
    }

    [Fact]
    public async Task GetLines_returns_not_found_for_an_unknown_entry()
    {
        (await _service.GetLinesAsync(Guid.NewGuid())).Error.Should().Be(JournalEntryErrors.NotFound);
    }

    // ---- E161 ----

    [Fact]
    public async Task AddLine_numbers_the_new_line_after_the_last_one_and_moves_the_row_version()
    {
        var entry = Tracked();
        var tax = NewAccount("2100");
        KnownAccounts(tax);
        JournalEntryLine? added = null;
        _repository.Setup(r => r.AddLine(It.IsAny<JournalEntryLine>())).Callback<JournalEntryLine>(l => added = l);

        var result = await _service.AddLineAsync(entry.Id, new SaveJournalLineDto
        {
            AccountId = tax.Id,
            Debit = 0m,
            Credit = 25m,
            Description = " VAT ",
            Version = CurrentVersion
        });

        result.IsSuccess.Should().BeTrue();
        added.Should().NotBeNull();
        added!.LineNumber.Should().Be(3);
        added.JournalEntryId.Should().Be(entry.Id);
        added.Credit.Should().Be(25m);
        added.Description.Should().Be("VAT");
        entry.UpdatedAt.Should().Be(Now.UtcDateTime);
        _repository.Verify(r => r.SetOriginalRowVersion(entry, It.IsAny<byte[]>()), Times.Once);
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AddLine_refuses_a_posted_entry_a_stale_version_and_an_invalid_line()
    {
        var posted = Tracked(NewDraft("Posted"));
        var draft = Tracked();
        var tax = NewAccount("2100");
        KnownAccounts(tax);

        var onPosted = await _service.AddLineAsync(posted.Id,
            new SaveJournalLineDto { AccountId = tax.Id, Credit = 5m, Version = CurrentVersion });
        var stale = await _service.AddLineAsync(draft.Id,
            new SaveJournalLineDto { AccountId = tax.Id, Credit = 5m, Version = StaleVersion });
        var invalid = await _service.AddLineAsync(draft.Id,
            new SaveJournalLineDto { AccountId = tax.Id, Debit = 5m, Credit = 5m, Version = CurrentVersion });
        var unknownAccount = await _service.AddLineAsync(draft.Id,
            new SaveJournalLineDto { AccountId = Guid.NewGuid(), Credit = 5m, Version = CurrentVersion });

        onPosted.Error.Should().Be(JournalEntryErrors.NotDraft);
        stale.Error.Should().Be(JournalEntryErrors.VersionConflict);
        invalid.Error.Should().Be(JournalEntryErrors.InvalidLine);
        unknownAccount.Error.Should().Be(JournalEntryErrors.AccountNotFound);
        _repository.Verify(r => r.AddLine(It.IsAny<JournalEntryLine>()), Times.Never);
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AddLine_refuses_an_inactive_account()
    {
        var entry = Tracked();
        var inactive = NewAccount("2100", isActive: false);
        KnownAccounts(inactive);

        var result = await _service.AddLineAsync(entry.Id,
            new SaveJournalLineDto { AccountId = inactive.Id, Credit = 5m, Version = CurrentVersion });

        result.Error.Should().Be(JournalEntryErrors.AccountInactive);
    }

    [Fact]
    public async Task AddLine_reports_a_conflict_when_the_save_loses_a_race()
    {
        var entry = Tracked();
        var tax = NewAccount("2100");
        KnownAccounts(tax);
        _repository.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ERP.Application.Common.Exceptions.ConcurrencyConflictException("race", new Exception()));

        var result = await _service.AddLineAsync(entry.Id,
            new SaveJournalLineDto { AccountId = tax.Id, Credit = 5m, Version = CurrentVersion });

        result.Error.Should().Be(JournalEntryErrors.VersionConflict);
    }

    // ---- E162 ----

    [Fact]
    public async Task UpdateLine_changes_the_line()
    {
        var entry = Tracked();
        var line = entry.Lines.First();
        var other = NewAccount("1200");
        KnownAccounts(other);

        var result = await _service.UpdateLineAsync(entry.Id, line.Id, new SaveJournalLineDto
        {
            AccountId = other.Id,
            Debit = 450m,
            Credit = 0m,
            Description = "Corrected",
            Version = CurrentVersion
        });

        result.IsSuccess.Should().BeTrue();
        line.AccountId.Should().Be(other.Id);
        line.Debit.Should().Be(450m);
        line.Description.Should().Be("Corrected");
        entry.UpdatedAt.Should().Be(Now.UtcDateTime);
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateLine_returns_not_found_for_a_line_of_another_entry()
    {
        var entry = Tracked();

        var result = await _service.UpdateLineAsync(entry.Id, Guid.NewGuid(), new SaveJournalLineDto
        {
            AccountId = Guid.NewGuid(),
            Debit = 1m,
            Version = CurrentVersion
        });

        result.Error.Should().Be(JournalEntryErrors.LineNotFound);
    }

    [Fact]
    public async Task UpdateLine_refuses_a_posted_entry()
    {
        var entry = Tracked(NewDraft("Posted"));

        var result = await _service.UpdateLineAsync(entry.Id, entry.Lines.First().Id, new SaveJournalLineDto
        {
            AccountId = Guid.NewGuid(),
            Debit = 1m,
            Version = CurrentVersion
        });

        result.Error.Should().Be(JournalEntryErrors.NotDraft);
    }

    // ---- E163 ----

    [Fact]
    public async Task RemoveLine_removes_it_and_keeps_the_numbers_without_gaps()
    {
        var entry = NewDraft();
        var extra = NewLine(NewAccount("5100"), 10m, 0m, 3);
        extra.JournalEntryId = entry.Id;
        entry.Lines.Add(extra);
        Tracked(entry);
        var first = entry.Lines.First();
        var second = entry.Lines.Skip(1).First();

        var result = await _service.RemoveLineAsync(entry.Id, first.Id, CurrentVersion);

        result.IsSuccess.Should().BeTrue();
        _repository.Verify(r => r.RemoveLine(first), Times.Once);
        second.LineNumber.Should().Be(1);
        extra.LineNumber.Should().Be(2);
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RemoveLine_is_allowed_even_when_fewer_than_two_lines_remain()
    {
        var entry = Tracked();

        var result = await _service.RemoveLineAsync(entry.Id, entry.Lines.First().Id, CurrentVersion);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task RemoveLine_checks_version_line_and_status()
    {
        var entry = Tracked();
        var posted = Tracked(NewDraft("Posted"));

        (await _service.RemoveLineAsync(entry.Id, entry.Lines.First().Id, null))
            .Error.Should().Be(JournalEntryErrors.InvalidVersion);
        (await _service.RemoveLineAsync(entry.Id, entry.Lines.First().Id, StaleVersion))
            .Error.Should().Be(JournalEntryErrors.VersionConflict);
        (await _service.RemoveLineAsync(entry.Id, Guid.NewGuid(), CurrentVersion))
            .Error.Should().Be(JournalEntryErrors.LineNotFound);
        (await _service.RemoveLineAsync(posted.Id, posted.Lines.First().Id, CurrentVersion))
            .Error.Should().Be(JournalEntryErrors.NotDraft);
        _repository.Verify(r => r.RemoveLine(It.IsAny<JournalEntryLine>()), Times.Never);
    }
}
