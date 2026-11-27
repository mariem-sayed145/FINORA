using ERP.Application.Common.Errors;
using ERP.Application.Common.Exceptions;
using ERP.Application.Common.Idempotency;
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

/// <summary>Post (E158) and reverse (E159).</summary>
public class JournalPostingTests
{
    private const string Key = "key-12345678";

    private readonly Mock<IJournalEntryRepository> _repository = new();
    private readonly Mock<IAuditLogRepository> _audit = new();
    private readonly List<AuditLog> _audits = [];
    private readonly PassThroughIdempotency _idempotency = new();
    private readonly JournalEntryServices _service;

    public JournalPostingTests()
    {
        _audit.Setup(a => a.AddAsync(It.IsAny<AuditLog>(), It.IsAny<CancellationToken>()))
            .Callback<AuditLog, CancellationToken>((log, _) => _audits.Add(log))
            .Returns(Task.CompletedTask);

        _repository.Setup(r => r.GetNextEntryNumberAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync("JE-000008");

        _service = new JournalEntryServices(_repository.Object, _audit.Object, new FixedTimeProvider(Now), _idempotency);
    }

    private JournalEntry Tracked(JournalEntry entry)
    {
        _repository.Setup(r => r.GetWithLinesForUpdateAsync(entry.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entry);
        _repository.Setup(r => r.GetWithLinesAsync(entry.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entry);
        return entry;
    }

    private static PostJournalEntryDto PostDto(string? version = null) =>
        new() { Version = version ?? CurrentVersion };

    private static ReverseJournalEntryDto ReverseDto(string reason = "Wrong account", DateOnly? date = null) =>
        new() { Reason = reason, ReversalDate = date, Version = CurrentVersion };

    // ---- Post (E158) ----

    [Fact]
    public async Task Post_marks_a_balanced_draft_as_posted_with_one_audit_record()
    {
        var entry = Tracked(NewDraft());

        var outcome = await _service.PostAsync(entry.Id, Key, PostDto());

        outcome.Result.IsSuccess.Should().BeTrue();
        outcome.StatusCode.Should().Be(200);
        outcome.Result.Data!.Status.Should().Be("Posted");
        entry.Status.Should().Be("Posted");
        entry.PostedAt.Should().Be(Now.UtcDateTime);
        _audits.Should().ContainSingle(a => a.Action == "JournalEntryPosted" && a.EntityId == entry.Id.ToString());
        _repository.Verify(r => r.SetOriginalRowVersion(entry, It.IsAny<byte[]>()), Times.Once);
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Post_requires_the_idempotency_key(string? key)
    {
        var entry = Tracked(NewDraft());

        var outcome = await _service.PostAsync(entry.Id, key, PostDto());

        outcome.Result.Error.Should().Be(IdempotencyErrors.KeyRequired);
        _idempotency.Calls.Should().Be(0);
        entry.Status.Should().Be("Draft");
    }

    [Theory]
    [InlineData("short")]
    public async Task Post_rejects_a_key_that_is_too_short(string key)
    {
        var entry = Tracked(NewDraft());

        var outcome = await _service.PostAsync(entry.Id, key, PostDto());

        outcome.Result.Error.Should().Be(IdempotencyErrors.KeyInvalid);
        _idempotency.Calls.Should().Be(0);
    }

    [Fact]
    public async Task Post_rejects_a_key_that_is_too_long()
    {
        var entry = Tracked(NewDraft());

        var outcome = await _service.PostAsync(entry.Id, new string('k', 129), PostDto());

        outcome.Result.Error.Should().Be(IdempotencyErrors.KeyInvalid);
    }

    [Fact]
    public async Task Post_rejects_an_unbalanced_entry_and_states_the_difference()
    {
        var entry = Tracked(NewDraft());
        entry.Lines.Last().Credit = 400m;

        var outcome = await _service.PostAsync(entry.Id, Key, PostDto());

        JournalEntryErrors.CodeOf(outcome.Result.Error).Should().Be(JournalEntryErrors.Unbalanced);
        outcome.Result.Error.Should().Contain("100");
        entry.Status.Should().Be("Draft");
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Post_rejects_an_entry_with_fewer_than_two_lines()
    {
        var entry = Tracked(NewDraft());
        entry.Lines.Remove(entry.Lines.Last());

        var outcome = await _service.PostAsync(entry.Id, Key, PostDto());

        JournalEntryErrors.CodeOf(outcome.Result.Error).Should().Be(JournalEntryErrors.NotEnoughLines);
    }

    [Fact]
    public async Task Post_rejects_an_inactive_account()
    {
        var entry = Tracked(NewDraft());
        entry.Lines.First().Account.IsActive = false;

        var outcome = await _service.PostAsync(entry.Id, Key, PostDto());

        JournalEntryErrors.CodeOf(outcome.Result.Error).Should().Be(JournalEntryErrors.AccountInactive);
    }

    [Theory]
    [InlineData("Posted")]
    [InlineData("Reversed")]
    public async Task Post_answers_already_posted_even_when_the_version_is_old(string status)
    {
        var entry = Tracked(NewDraft(status));

        var outcome = await _service.PostAsync(entry.Id, Key, PostDto(StaleVersion));

        outcome.Result.Error.Should().Be(JournalEntryErrors.AlreadyPosted);
    }

    [Fact]
    public async Task Post_rejects_an_old_version()
    {
        var entry = Tracked(NewDraft());

        var outcome = await _service.PostAsync(entry.Id, Key, PostDto(StaleVersion));

        outcome.Result.Error.Should().Be(JournalEntryErrors.VersionConflict);
        entry.Status.Should().Be("Draft");
    }

    [Fact]
    public async Task Post_reports_a_conflict_found_while_saving()
    {
        var entry = Tracked(NewDraft());
        _repository.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException("conflict", null!));

        var outcome = await _service.PostAsync(entry.Id, Key, PostDto());

        outcome.Result.Error.Should().Be(JournalEntryErrors.VersionConflict);
    }

    [Fact]
    public async Task Post_returns_not_found_for_an_unknown_entry()
    {
        var outcome = await _service.PostAsync(Guid.NewGuid(), Key, PostDto());

        outcome.Result.Error.Should().Be(JournalEntryErrors.NotFound);
    }

    // ---- Reverse (E159) ----

    [Fact]
    public async Task Reverse_creates_a_mirrored_posted_entry_and_marks_the_original_reversed()
    {
        var original = Tracked(NewDraft("Posted", "Invoice"));
        original.SourceId = Guid.NewGuid();

        JournalEntry? reversal = null;
        _repository.Setup(r => r.AddAsync(It.IsAny<JournalEntry>(), It.IsAny<CancellationToken>()))
            .Callback<JournalEntry, CancellationToken>((entry, _) => reversal = entry)
            .Returns(Task.CompletedTask);
        _repository.Setup(r => r.GetWithLinesAsync(It.Is<Guid>(id => id != original.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => reversal);

        var outcome = await _service.ReverseAsync(original.Id, Key, ReverseDto("  Wrong account "));

        outcome.Result.IsSuccess.Should().BeTrue();
        outcome.StatusCode.Should().Be(201);

        original.Status.Should().Be("Reversed");

        reversal.Should().NotBeNull();
        reversal!.EntryNumber.Should().Be("JE-000008");
        reversal.Status.Should().Be("Posted");
        reversal.ReversalOfJournalEntryId.Should().Be(original.Id);
        reversal.SourceType.Should().Be("Invoice");
        reversal.SourceId.Should().Be(original.SourceId);
        reversal.ManualEntryReason.Should().Be("Wrong account");
        reversal.PostedAt.Should().Be(Now.UtcDateTime);
        reversal.EntryDate.Should().Be(new DateOnly(2026, 11, 9));

        reversal.Lines.Should().HaveCount(2);
        foreach (var mirrored in reversal.Lines)
        {
            var source = original.Lines.Single(line => line.AccountId == mirrored.AccountId);
            mirrored.Debit.Should().Be(source.Credit);
            mirrored.Credit.Should().Be(source.Debit);
            mirrored.LineNumber.Should().Be(source.LineNumber);
        }

        outcome.Result.Data!.ReversesEntryId.Should().Be(original.Id);
        _audits.Select(a => a.Action).Should().BeEquivalentTo("JournalEntryReversed", "JournalEntryReversalPosted");
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Reverse_uses_the_date_that_was_sent()
    {
        var original = Tracked(NewDraft("Posted"));
        JournalEntry? reversal = null;
        _repository.Setup(r => r.AddAsync(It.IsAny<JournalEntry>(), It.IsAny<CancellationToken>()))
            .Callback<JournalEntry, CancellationToken>((entry, _) => reversal = entry)
            .Returns(Task.CompletedTask);

        await _service.ReverseAsync(original.Id, Key, ReverseDto(date: new DateOnly(2026, 12, 1)));

        reversal!.EntryDate.Should().Be(new DateOnly(2026, 12, 1));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Reverse_requires_a_reason(string reason)
    {
        var original = Tracked(NewDraft("Posted"));

        var outcome = await _service.ReverseAsync(original.Id, Key, ReverseDto(reason));

        outcome.Result.Error.Should().Be(JournalEntryErrors.ReasonRequired);
        original.Status.Should().Be("Posted");
    }

    [Fact]
    public async Task Reverse_requires_the_idempotency_key()
    {
        var original = Tracked(NewDraft("Posted"));

        var outcome = await _service.ReverseAsync(original.Id, null, ReverseDto());

        outcome.Result.Error.Should().Be(IdempotencyErrors.KeyRequired);
    }

    [Fact]
    public async Task Reverse_refuses_a_draft()
    {
        var original = Tracked(NewDraft());

        var outcome = await _service.ReverseAsync(original.Id, Key, ReverseDto());

        outcome.Result.Error.Should().Be(JournalEntryErrors.NotPosted);
    }

    [Fact]
    public async Task Reverse_refuses_an_entry_that_is_already_reversed()
    {
        var original = Tracked(NewDraft("Reversed"));

        var outcome = await _service.ReverseAsync(original.Id, Key, ReverseDto());

        outcome.Result.Error.Should().Be(JournalEntryErrors.AlreadyReversed);
    }

    [Fact]
    public async Task Reverse_refuses_to_reverse_a_reversal()
    {
        var reversal = Tracked(NewDraft("Posted"));
        reversal.ReversalOfJournalEntryId = Guid.NewGuid();

        var outcome = await _service.ReverseAsync(reversal.Id, Key, ReverseDto());

        outcome.Result.Error.Should().Be(JournalEntryErrors.CannotReverseReversal);
    }

    [Fact]
    public async Task Reverse_rejects_an_old_version()
    {
        var original = Tracked(NewDraft("Posted"));
        var dto = new ReverseJournalEntryDto { Reason = "x", Version = StaleVersion };

        var outcome = await _service.ReverseAsync(original.Id, Key, dto);

        outcome.Result.Error.Should().Be(JournalEntryErrors.VersionConflict);
        original.Status.Should().Be("Posted");
    }

    [Fact]
    public async Task Reverse_returns_not_found_for_an_unknown_entry()
    {
        var outcome = await _service.ReverseAsync(Guid.NewGuid(), Key, ReverseDto());

        outcome.Result.Error.Should().Be(JournalEntryErrors.NotFound);
    }

    // ---- Error helpers ----

    [Fact]
    public void CodeOf_returns_the_code_before_the_message()
    {
        JournalEntryErrors.CodeOf(JournalEntryErrors.With("JOURNAL_UNBALANCED", "differ by 5: check")).Should().Be("JOURNAL_UNBALANCED");
        JournalEntryErrors.CodeOf("JOURNAL_ENTRY_NOT_FOUND").Should().Be("JOURNAL_ENTRY_NOT_FOUND");
        JournalEntryErrors.CodeOf(null).Should().BeEmpty();
    }
}
