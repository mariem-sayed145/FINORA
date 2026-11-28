using System.Linq.Expressions;
using AutoMapper;
using ERP.Application.Common.Errors;
using ERP.Application.DTOs.Expenses;
using ERP.Application.Mapping.Expenses;
using ERP.Application.Repositories.Expenses;
using ERP.Application.Services.Implementations.Expenses;
using ERP.Domain.Entities.Expenses;
using ERP.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ERP.ExpenseTests;

/// <summary>
/// Unit tests for <see cref="ExpenseServices"/> covering endpoints
/// E140–E145 (SRS-FR-046..050, SRS-EXP-001..006).
/// </summary>
public sealed class ExpenseServicesTests
{
    private readonly Mock<IExpenseRepository> _repository = new(MockBehavior.Loose);
    private readonly Mock<IExpenseCategoryRepository> _categories = new(MockBehavior.Loose);
    private readonly IMapper _mapper;

    public ExpenseServicesTests()
    {
        var config = new MapperConfiguration(
            cfg =>
            {
                cfg.AddProfile<ExpenseMappingProfile>();
                cfg.AddProfile<ExpenseCategoryMappingProfile>();
            },
            NullLoggerFactory.Instance);
        _mapper = config.CreateMapper();
    }

    private ExpenseServices CreateSut() => new(_repository.Object, _categories.Object, _mapper);

    // ---------- E141: create ----------

    [Fact]
    public async Task CreateAsync_ShouldRecordSubmittedExpense()
    {
        SetupActiveCategory();
        Expense? added = null;

        _repository
            .Setup(r => r.FindAsync(It.IsAny<Expression<Func<Expense, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Expense?)null);
        _repository
            .Setup(r => r.AddAsync(It.IsAny<Expense>(), It.IsAny<CancellationToken>()))
            .Callback<Expense, CancellationToken>((e, _) => added = e)
            .Returns(Task.CompletedTask);
        _repository.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await CreateSut().CreateAsync(new CreateExpenseDto
        {
            Amount = 1200m,
            ExpenseDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)),
            CategoryId = ActiveCategoryId,
            Description = "Client site visit transport"
        });

        result.IsSuccess.Should().BeTrue();
        added.Should().NotBeNull();
        added!.Status.Should().Be(ExpenseStatus.Submitted);
        added.Amount.Should().Be(1200m);
        added.ReferenceNumber.Should().StartWith("EXP-");
    }

    [Fact]
    public async Task CreateAsync_ShouldRejectNonPositiveAmount()
    {
        var result = await CreateSut().CreateAsync(new CreateExpenseDto
        {
            Amount = 0,
            ExpenseDate = DateOnly.FromDateTime(DateTime.UtcNow),
            CategoryId = ActiveCategoryId,
            Description = "x"
        });

        result.Error.Should().Be(ExpenseErrors.InvalidAmount);
    }

    [Fact]
    public async Task CreateAsync_ShouldRejectFutureDate()
    {
        var result = await CreateSut().CreateAsync(new CreateExpenseDto
        {
            Amount = 10m,
            ExpenseDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3)),
            CategoryId = ActiveCategoryId,
            Description = "x"
        });

        result.Error.Should().Be(ExpenseErrors.FutureDate);
    }

    [Fact]
    public async Task CreateAsync_ShouldRejectInactiveOrMissingCategory()
    {
        _categories
            .Setup(r => r.FindAsync(It.IsAny<Expression<Func<ExpenseCategory, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ExpenseCategory { Id = ActiveCategoryId, IsActive = false });

        var result = await CreateSut().CreateAsync(new CreateExpenseDto
        {
            Amount = 10m,
            ExpenseDate = DateOnly.FromDateTime(DateTime.UtcNow),
            CategoryId = ActiveCategoryId,
            Description = "x"
        });

        result.Error.Should().Be(ExpenseErrors.CategoryNotActive);
    }

    // ---------- E143: update ----------

    [Fact]
    public async Task UpdateAsync_ShouldRejectWhenRejectedReadOnly()
    {
        var expense = BuildExpense(ExpenseStatus.Rejected);
        SetupForUpdate(expense);

        var result = await CreateSut().UpdateAsync(expense.Id, new UpdateExpenseDto
        {
            Amount = 5m,
            ExpenseDate = DateOnly.FromDateTime(DateTime.UtcNow),
            CategoryId = ActiveCategoryId,
            Description = "x",
            Version = Convert.ToBase64String([1, 2, 3])
        });

        result.Error.Should().Be(ExpenseErrors.RejectedReadOnly);
    }

    [Fact]
    public async Task UpdateAsync_ShouldApplyChangesWhenValid()
    {
        var expense = BuildExpense(ExpenseStatus.Submitted);
        SetupForUpdate(expense);
        SetupActiveCategory();
        _repository.Setup(r => r.SetOriginalRowVersion(It.IsAny<Expense>(), It.IsAny<byte[]>()));
        _repository.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await CreateSut().UpdateAsync(expense.Id, new UpdateExpenseDto
        {
            Amount = 99m,
            ExpenseDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2)),
            CategoryId = ActiveCategoryId,
            Description = "  Updated desc  ",
            Version = Convert.ToBase64String([1, 2, 3])
        });

        result.IsSuccess.Should().BeTrue();
        expense.Amount.Should().Be(99m);
        expense.Description.Should().Be("Updated desc");
    }

    // ---------- E144 / E145: approve / reject ----------

    [Fact]
    public async Task ApproveAsync_ShouldMoveSubmittedToApproved()
    {
        var expense = BuildExpense(ExpenseStatus.Submitted);
        SetupForUpdate(expense);
        _repository.Setup(r => r.SetOriginalRowVersion(It.IsAny<Expense>(), It.IsAny<byte[]>()));
        _repository.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await CreateSut().ApproveAsync(
            expense.Id,
            new ApproveExpenseDto { Version = Convert.ToBase64String([1, 2, 3]) });

        result.IsSuccess.Should().BeTrue();
        expense.Status.Should().Be(ExpenseStatus.Approved);
    }

    [Fact]
    public async Task ApproveAsync_ShouldRejectAlreadyApproved()
    {
        var expense = BuildExpense(ExpenseStatus.Approved);
        SetupForUpdate(expense);

        var result = await CreateSut().ApproveAsync(
            expense.Id,
            new ApproveExpenseDto { Version = Convert.ToBase64String([1, 2, 3]) });

        result.Error.Should().Be(ExpenseErrors.InvalidTransition);
    }

    [Fact]
    public async Task RejectAsync_ShouldRequireReason()
    {
        var result = await CreateSut().RejectAsync(
            Guid.NewGuid(),
            new RejectExpenseDto { Reason = "   ", Version = "AAAAAAA=" });

        result.Error.Should().Be(ExpenseErrors.RejectionReasonRequired);
    }

    [Fact]
    public async Task RejectAsync_ShouldMoveSubmittedToRejectedAndStoreReason()
    {
        var expense = BuildExpense(ExpenseStatus.Submitted);
        SetupForUpdate(expense);
        _repository.Setup(r => r.SetOriginalRowVersion(It.IsAny<Expense>(), It.IsAny<byte[]>()));
        _repository.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await CreateSut().RejectAsync(expense.Id, new RejectExpenseDto
        {
            Reason = "Missing receipt",
            Version = Convert.ToBase64String([1, 2, 3])
        });

        result.IsSuccess.Should().BeTrue();
        expense.Status.Should().Be(ExpenseStatus.Rejected);
        expense.Notes.Should().Be("Missing receipt");
    }

    // ---------- E142: get by id ----------

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNotFoundWhenMissing()
    {
        _repository
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Expense?)null);

        var result = await CreateSut().GetByIdAsync(Guid.NewGuid());

        result.Error.Should().Be(ExpenseErrors.NotFound);
    }

    // ---------- constructor guard ----------

    [Fact]
    public void Constructor_ShouldThrowWhenDependenciesAreNull()
    {
        var actRepo = () => new ExpenseServices(null!, _categories.Object, _mapper);
        var actCat = () => new ExpenseServices(_repository.Object, null!, _mapper);
        var actMapper = () => new ExpenseServices(_repository.Object, _categories.Object, null!);

        actRepo.Should().Throw<ArgumentNullException>();
        actCat.Should().Throw<ArgumentNullException>();
        actMapper.Should().Throw<ArgumentNullException>();
    }

    // ---------- helpers ----------

    private static readonly Guid ActiveCategoryId =
        Guid.Parse("30000000-0000-0000-0000-000000000001");

    private void SetupActiveCategory()
    {
        _categories
            .Setup(r => r.FindAsync(It.IsAny<Expression<Func<ExpenseCategory, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ExpenseCategory
            {
                Id = ActiveCategoryId,
                Code = "EXP-TRAVEL",
                Name = "Travel",
                IsActive = true
            });
    }

    private void SetupForUpdate(Expense expense)
    {
        _repository
            .Setup(r => r.GetByIdForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expense);
    }

    private static Expense BuildExpense(ExpenseStatus status) => new()
    {
        Id = Guid.NewGuid(),
        ReferenceNumber = "EXP-20261111-001",
        Description = "Test expense",
        Amount = 100m,
        ExpenseDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)),
        ExpenseCategoryId = ActiveCategoryId,
        Status = status,
        CreatedAt = DateTime.UtcNow,
        RowVersion = [1, 2, 3]
    };
}
