using System.Linq.Expressions;
using AutoMapper;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Exceptions;
using ERP.Application.Common.Models;
using ERP.Application.DTOs.Accounting;
using ERP.Application.Repositories.Accounting;
using ERP.Application.Services.Implementations.Accounting;
using ERP.Domain.Entities.Accounting;
using FluentAssertions;
using Moq;

namespace ERP.UnitTests;

public class AccountServicesTests
{
    private static readonly byte[] RowVersion = [1, 2, 3, 4, 5, 6, 7, 8];
    private static readonly string CurrentVersion = Convert.ToBase64String(RowVersion);

    private readonly Mock<IAccountRepository> _repository = new();
    private readonly AccountServices _service;

    public AccountServicesTests()
    {
        // A hand-made mapper keeps these tests independent of AutoMapper's configuration.
        var mapper = new Mock<IMapper>();
        mapper.Setup(m => m.Map<AccountDto>(It.IsAny<object>()))
            .Returns((object source) => ToDto((Account)source));
        mapper.Setup(m => m.Map<IReadOnlyList<AccountDto>>(It.IsAny<object>()))
            .Returns((object source) =>
                (IReadOnlyList<AccountDto>)((IReadOnlyList<Account>)source).Select(ToDto).ToList());

        _service = new AccountServices(_repository.Object, mapper.Object);
    }

    private static AccountDto ToDto(Account account) => new()
    {
        Id = account.Id,
        Code = account.Code,
        Name = account.Name,
        Type = account.AccountType,
        Description = account.Description,
        ParentId = account.ParentAccountId,
        IsActive = account.IsActive,
        Version = Convert.ToBase64String(account.RowVersion)
    };

    private static Account NewAccount(string code = "1100", bool isActive = true) => new()
    {
        Code = code,
        Name = "Cash",
        AccountType = "Asset",
        IsActive = isActive,
        RowVersion = (byte[])RowVersion.Clone()
    };

    private Account Existing(string code = "1100", bool isActive = true)
    {
        var account = NewAccount(code, isActive);
        _repository.Setup(r => r.GetByIdForUpdateAsync(account.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);
        _repository.Setup(r => r.GetByIdAsync(account.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);
        return account;
    }

    // ---- Create (E147) ----

    [Fact]
    public async Task Create_normalises_the_code_and_activates_the_account()
    {
        Account? saved = null;
        _repository.Setup(r => r.AddAsync(It.IsAny<Account>(), It.IsAny<CancellationToken>()))
            .Callback<Account, CancellationToken>((account, _) => saved = account)
            .Returns(Task.CompletedTask);

        var result = await _service.CreateAsync(
            new CreateAccountDto { Code = " 1250 ", Name = " Prepaid ", Type = "asset" });

        result.IsSuccess.Should().BeTrue();
        saved.Should().NotBeNull();
        saved!.Code.Should().Be("1250");
        saved.Name.Should().Be("Prepaid");
        saved.AccountType.Should().Be("Asset");
        saved.IsActive.Should().BeTrue();
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Create_rejects_an_unknown_type()
    {
        var result = await _service.CreateAsync(new CreateAccountDto { Code = "9", Name = "X", Type = "Income" });

        result.Error.Should().Be(AccountErrors.InvalidType);
        _repository.Verify(r => r.AddAsync(It.IsAny<Account>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_rejects_a_missing_parent()
    {
        var result = await _service.CreateAsync(
            new CreateAccountDto { Code = "1250", Name = "X", Type = "Asset", ParentId = Guid.NewGuid() });

        result.Error.Should().Be(AccountErrors.ParentNotFound);
    }

    [Fact]
    public async Task Create_rejects_a_duplicate_code()
    {
        _repository.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Account, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewAccount("1250"));

        var result = await _service.CreateAsync(new CreateAccountDto { Code = "1250", Name = "X", Type = "Asset" });

        result.Error.Should().Be(AccountErrors.DuplicateCode);
        _repository.Verify(r => r.AddAsync(It.IsAny<Account>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---- Read (E146, E148) ----

    [Fact]
    public async Task GetById_returns_not_found_for_an_unknown_account()
    {
        var result = await _service.GetByIdAsync(Guid.NewGuid());

        result.Error.Should().Be(AccountErrors.NotFound);
    }

    [Fact]
    public async Task GetById_returns_the_account_with_its_version()
    {
        var account = Existing();

        var result = await _service.GetByIdAsync(account.Id);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Code.Should().Be("1100");
        result.Data.Version.Should().Be(CurrentVersion);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task GetAll_rejects_bad_paging(int page, int pageSize)
    {
        var result = await _service.GetAllAsync(new GetAccountsQueryDto { Page = page, PageSize = pageSize });

        result.Error.Should().Be(AccountErrors.InvalidPaging);
    }

    [Fact]
    public async Task GetAll_rejects_an_unknown_sort_field_and_an_unknown_type()
    {
        (await _service.GetAllAsync(new GetAccountsQueryDto { SortBy = "balance" }))
            .Error.Should().Be(AccountErrors.InvalidSort);
        (await _service.GetAllAsync(new GetAccountsQueryDto { SortDirection = "up" }))
            .Error.Should().Be(AccountErrors.InvalidSort);
        (await _service.GetAllAsync(new GetAccountsQueryDto { Type = "Income" }))
            .Error.Should().Be(AccountErrors.InvalidType);
    }

    [Fact]
    public async Task GetAll_returns_the_requested_page()
    {
        var accounts = new List<Account> { NewAccount("1100"), NewAccount("1200") };
        _repository.Setup(r => r.GetAllAsync(
                2, 2,
                It.IsAny<Expression<Func<Account, bool>>>(),
                It.IsAny<Func<IQueryable<Account>, IOrderedQueryable<Account>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedList<Account>(accounts, 5, 2, 2));

        var result = await _service.GetAllAsync(new GetAccountsQueryDto { Page = 2, PageSize = 2, Type = "asset" });

        result.IsSuccess.Should().BeTrue();
        result.Data!.Items.Select(a => a.Code).Should().Equal("1100", "1200");
        result.Data.TotalCount.Should().Be(5);
        result.Data.TotalPages.Should().Be(3);
    }

    // ---- Update (E149) ----

    [Fact]
    public async Task Update_rejects_a_stale_version()
    {
        var account = Existing();

        var result = await _service.UpdateAsync(account.Id, new UpdateAccountDto
        {
            Name = "New name",
            Version = Convert.ToBase64String(new byte[] { 9, 9, 9, 9, 9, 9, 9, 9 })
        });

        result.Error.Should().Be(AccountErrors.VersionConflict);
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Update_rejects_a_version_that_is_not_base64()
    {
        var account = Existing();

        var result = await _service.UpdateAsync(account.Id, new UpdateAccountDto { Name = "X", Version = "###" });

        result.Error.Should().Be(AccountErrors.InvalidVersion);
    }

    [Fact]
    public async Task Update_returns_not_found_for_an_unknown_account()
    {
        var result = await _service.UpdateAsync(
            Guid.NewGuid(), new UpdateAccountDto { Name = "X", Version = CurrentVersion });

        result.Error.Should().Be(AccountErrors.NotFound);
    }

    [Fact]
    public async Task Update_changes_name_description_and_parent()
    {
        var account = Existing();
        var parent = NewAccount("1000");
        _repository.Setup(r => r.GetByIdAsync(parent.Id, It.IsAny<CancellationToken>())).ReturnsAsync(parent);

        var result = await _service.UpdateAsync(account.Id, new UpdateAccountDto
        {
            Name = "  Cash and bank  ",
            Description = "Bank balances",
            ParentId = parent.Id,
            Version = CurrentVersion
        });

        result.IsSuccess.Should().BeTrue();
        account.Name.Should().Be("Cash and bank");
        account.Description.Should().Be("Bank balances");
        account.ParentAccountId.Should().Be(parent.Id);
        _repository.Verify(r => r.SetOriginalRowVersion(account, It.IsAny<byte[]>()), Times.Once);
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Update_refuses_to_change_code_or_type_after_posting()
    {
        var account = Existing();
        _repository.Setup(r => r.HasPostedLinesAsync(account.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var codeChange = await _service.UpdateAsync(account.Id,
            new UpdateAccountDto { Name = "Cash", Code = "1199", Version = CurrentVersion });
        var typeChange = await _service.UpdateAsync(account.Id,
            new UpdateAccountDto { Name = "Cash", Type = "Liability", Version = CurrentVersion });

        codeChange.Error.Should().Be(AccountErrors.HasPostedLines);
        typeChange.Error.Should().Be(AccountErrors.HasPostedLines);
        account.Code.Should().Be("1100");
        account.AccountType.Should().Be("Asset");
    }

    [Fact]
    public async Task Update_allows_the_same_code_and_type_even_after_posting()
    {
        var account = Existing();
        _repository.Setup(r => r.HasPostedLinesAsync(account.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _service.UpdateAsync(account.Id,
            new UpdateAccountDto { Name = "Renamed", Code = "1100", Type = "asset", Version = CurrentVersion });

        result.IsSuccess.Should().BeTrue();
        account.Name.Should().Be("Renamed");
    }

    [Fact]
    public async Task Update_changes_the_code_when_nothing_is_posted_and_rejects_a_taken_code()
    {
        var account = Existing();
        _repository.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Account, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewAccount("1199"));

        var taken = await _service.UpdateAsync(account.Id,
            new UpdateAccountDto { Name = "Cash", Code = "1199", Version = CurrentVersion });

        taken.Error.Should().Be(AccountErrors.DuplicateCode);

        _repository.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Account, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Account?)null);

        var free = await _service.UpdateAsync(account.Id,
            new UpdateAccountDto { Name = "Cash", Code = "1198", Version = CurrentVersion });

        free.IsSuccess.Should().BeTrue();
        account.Code.Should().Be("1198");
    }

    [Fact]
    public async Task Update_rejects_a_parent_that_would_create_a_loop()
    {
        var account = Existing();
        var child = NewAccount("1110");
        _repository.Setup(r => r.GetByIdAsync(child.Id, It.IsAny<CancellationToken>())).ReturnsAsync(child);
        _repository.Setup(r => r.WouldCreateCycleAsync(account.Id, child.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _service.UpdateAsync(account.Id,
            new UpdateAccountDto { Name = "Cash", ParentId = child.Id, Version = CurrentVersion });

        result.Error.Should().Be(AccountErrors.ParentCycle);
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Update_reports_a_conflict_when_the_save_loses_a_race()
    {
        var account = Existing();
        _repository.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException("race", new Exception()));

        var result = await _service.UpdateAsync(account.Id,
            new UpdateAccountDto { Name = "Cash", Version = CurrentVersion });

        result.Error.Should().Be(AccountErrors.VersionConflict);
    }

    // ---- Activate / deactivate (E150, E151) ----

    [Fact]
    public async Task Deactivate_switches_the_account_off()
    {
        var account = Existing();

        var result = await _service.DeactivateAsync(account.Id, new AccountStateChangeDto { Version = CurrentVersion });

        result.IsSuccess.Should().BeTrue();
        account.IsActive.Should().BeFalse();
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Deactivate_is_refused_while_draft_entries_use_the_account()
    {
        var account = Existing();
        _repository.Setup(r => r.HasDraftLinesAsync(account.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _service.DeactivateAsync(account.Id, new AccountStateChangeDto { Version = CurrentVersion });

        result.Error.Should().Be(AccountErrors.InUse);
        account.IsActive.Should().BeTrue();
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Activate_switches_the_account_on()
    {
        var account = Existing(isActive: false);

        var result = await _service.ActivateAsync(account.Id, new AccountStateChangeDto { Version = CurrentVersion });

        result.IsSuccess.Should().BeTrue();
        account.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Activate_on_an_active_account_changes_nothing()
    {
        var account = Existing();

        var result = await _service.ActivateAsync(account.Id, new AccountStateChangeDto { Version = CurrentVersion });

        result.IsSuccess.Should().BeTrue();
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Activate_and_deactivate_reject_a_stale_version()
    {
        var account = Existing();
        var stale = new AccountStateChangeDto { Version = Convert.ToBase64String(new byte[] { 9, 9, 9, 9, 9, 9, 9, 9 }) };

        (await _service.ActivateAsync(account.Id, stale)).Error.Should().Be(AccountErrors.VersionConflict);
        (await _service.DeactivateAsync(account.Id, stale)).Error.Should().Be(AccountErrors.VersionConflict);
    }

    [Fact]
    public async Task Activate_returns_not_found_for_an_unknown_account()
    {
        var result = await _service.ActivateAsync(Guid.NewGuid(), new AccountStateChangeDto { Version = CurrentVersion });

        result.Error.Should().Be(AccountErrors.NotFound);
    }
}
