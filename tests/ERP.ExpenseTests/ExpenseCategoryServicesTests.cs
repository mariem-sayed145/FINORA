using System.Linq.Expressions;
using AutoMapper;
using ERP.Application.Common.Errors;
using ERP.Application.DTOs.Expenses;
using ERP.Application.Mapping.Expenses;
using ERP.Application.Repositories.Expenses;
using ERP.Application.Services.Implementations.Expenses;
using ERP.Domain.Entities.Expenses;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ERP.ExpenseTests;

/// <summary>
/// Unit tests for <see cref="ExpenseCategoryServices"/> covering the five
/// endpoints E135–E139 (SRS-FR-047, SRS-EXP-002).
/// </summary>
public sealed class ExpenseCategoryServicesTests
{
    private readonly Mock<IExpenseCategoryRepository> _repository = new(MockBehavior.Loose);
    private readonly IMapper _mapper;

    public ExpenseCategoryServicesTests()
    {
        var config = new MapperConfiguration(
            cfg => cfg.AddProfile<ExpenseCategoryMappingProfile>(),
            NullLoggerFactory.Instance);
        _mapper = config.CreateMapper();
    }

    private ExpenseCategoryServices CreateSut() => new(_repository.Object, _mapper);

    // ---------- E135: list ----------

    [Fact]
    public async Task GetAllAsync_ShouldReturnPagedResultMappedToDto()
    {
        var category = BuildCategory("TRAVEL", "Travel");

        _repository
            .Setup(r => r.GetAllAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Expression<Func<ExpenseCategory, bool>>>(),
                It.IsAny<Func<IQueryable<ExpenseCategory>, IOrderedQueryable<ExpenseCategory>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ERP.Application.Common.Models.PaginatedList<ExpenseCategory>(
                new List<ExpenseCategory> { category }, 1, 1, 10));

        var result = await CreateSut().GetAllAsync(new GetExpenseCategoriesQueryDto());

        result.TotalCount.Should().Be(1);
        result.Items.Should().ContainSingle();
        result.Items[0].Code.Should().Be("TRAVEL");
        result.Items[0].Name.Should().Be("Travel");
        result.Items[0].IsActive.Should().BeTrue();
    }

    // ---------- E136: create ----------

    [Fact]
    public async Task CreateAsync_ShouldNormalizeCodeAndActivate()
    {
        ExpenseCategory? added = null;
        _repository
            .Setup(r => r.FindAsync(
                It.IsAny<Expression<Func<ExpenseCategory, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ExpenseCategory?)null);
        _repository
            .Setup(r => r.AddAsync(It.IsAny<ExpenseCategory>(), It.IsAny<CancellationToken>()))
            .Callback<ExpenseCategory, CancellationToken>((e, _) => added = e)
            .Returns(Task.CompletedTask);
        _repository
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var dto = new CreateExpenseCategoryDto
        {
            Code = "  travel  ",
            Name = "  Travel  ",
            Description = "  Client trips  "
        };

        var result = await CreateSut().CreateAsync(dto);

        result.IsSuccess.Should().BeTrue();
        added.Should().NotBeNull();
        added!.Code.Should().Be("TRAVEL");
        added.Name.Should().Be("Travel");
        added.Description.Should().Be("Client trips");
        added.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task CreateAsync_ShouldRejectDuplicateCode()
    {
        _repository
            .SetupSequence(r => r.FindAsync(
                It.IsAny<Expression<Func<ExpenseCategory, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(BuildCategory("TRAVEL", "Something else"))
            .ReturnsAsync((ExpenseCategory?)null);

        var result = await CreateSut().CreateAsync(
            new CreateExpenseCategoryDto { Code = "travel", Name = "Travel" });

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ExpenseCategoryErrors.DuplicateCode);
    }

    [Fact]
    public async Task CreateAsync_ShouldRejectDuplicateName()
    {
        _repository
            .SetupSequence(r => r.FindAsync(
                It.IsAny<Expression<Func<ExpenseCategory, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ExpenseCategory?)null)
            .ReturnsAsync(BuildCategory("OTHER", "Travel"));

        var result = await CreateSut().CreateAsync(
            new CreateExpenseCategoryDto { Code = "TRV", Name = "travel" });

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ExpenseCategoryErrors.DuplicateName);
    }

    // ---------- E137: update ----------

    [Fact]
    public async Task UpdateAsync_ShouldReturnNotFoundWhenMissing()
    {
        _repository
            .Setup(r => r.GetByIdForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ExpenseCategory?)null);

        var result = await CreateSut().UpdateAsync(
            Guid.NewGuid(),
            new UpdateExpenseCategoryDto { Code = "X", Name = "Y", Version = "AAAAAAA=" });

        result.Error.Should().Be(ExpenseCategoryErrors.NotFound);
    }

    [Fact]
    public async Task UpdateAsync_ShouldRejectInvalidVersionToken()
    {
        _repository
            .Setup(r => r.GetByIdForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(BuildCategory("TRAVEL", "Travel"));

        var result = await CreateSut().UpdateAsync(
            Guid.NewGuid(),
            new UpdateExpenseCategoryDto { Code = "X", Name = "Y", Version = "not-base64!!" });

        result.Error.Should().Be(ExpenseCategoryErrors.InvalidVersion);
    }

    [Fact]
    public async Task UpdateAsync_ShouldRejectStaleVersion()
    {
        var category = BuildCategory("TRAVEL", "Travel");
        category.RowVersion = [1, 2, 3];

        _repository
            .Setup(r => r.GetByIdForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(category);

        var stale = Convert.ToBase64String([9, 9, 9]);

        var result = await CreateSut().UpdateAsync(
            category.Id,
            new UpdateExpenseCategoryDto { Code = "TRAVEL", Name = "Travel", Version = stale });

        result.Error.Should().Be(ExpenseCategoryErrors.VersionConflict);
    }

    [Fact]
    public async Task UpdateAsync_ShouldApplyChangesWhenVersionMatches()
    {
        var category = BuildCategory("TRAVEL", "Travel");
        category.RowVersion = [1, 2, 3];

        _repository
            .Setup(r => r.GetByIdForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(category);
        _repository
            .Setup(r => r.FindAsync(
                It.IsAny<Expression<Func<ExpenseCategory, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ExpenseCategory?)null);
        _repository
            .Setup(r => r.SetOriginalRowVersion(It.IsAny<ExpenseCategory>(), It.IsAny<byte[]>()));
        _repository
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var result = await CreateSut().UpdateAsync(
            category.Id,
            new UpdateExpenseCategoryDto
            {
                Code = " trv ",
                Name = " Travel & Meals ",
                Description = " Updated ",
                Version = Convert.ToBase64String([1, 2, 3])
            });

        result.IsSuccess.Should().BeTrue();
        category.Code.Should().Be("TRV");
        category.Name.Should().Be("Travel & Meals");
        category.Description.Should().Be("Updated");
    }

    // ---------- E138 / E139: activate / deactivate ----------

    [Fact]
    public async Task DeactivateAsync_ShouldSetInactive()
    {
        var category = BuildCategory("TRAVEL", "Travel", isActive: true);

        _repository
            .Setup(r => r.GetByIdForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(category);
        _repository
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var result = await CreateSut().DeactivateAsync(category.Id);

        result.IsSuccess.Should().BeTrue();
        category.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task ActivateAsync_ShouldSetActive()
    {
        var category = BuildCategory("TRAVEL", "Travel", isActive: false);

        _repository
            .Setup(r => r.GetByIdForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(category);
        _repository
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var result = await CreateSut().ActivateAsync(category.Id);

        result.IsSuccess.Should().BeTrue();
        category.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task DeactivateAsync_ShouldBeIdempotent()
    {
        var category = BuildCategory("TRAVEL", "Travel", isActive: false);

        _repository
            .Setup(r => r.GetByIdForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(category);

        var result = await CreateSut().DeactivateAsync(category.Id);

        result.IsSuccess.Should().BeTrue();
        _repository.Verify(
            r => r.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ActivateAsync_ShouldReturnNotFoundWhenMissing()
    {
        _repository
            .Setup(r => r.GetByIdForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ExpenseCategory?)null);

        var result = await CreateSut().ActivateAsync(Guid.NewGuid());

        result.Error.Should().Be(ExpenseCategoryErrors.NotFound);
    }

    // ---------- constructor guard ----------

    [Fact]
    public void Constructor_ShouldThrowWhenRepositoryIsNull()
    {
        var act = () => new ExpenseCategoryServices(null!, _mapper);

        act.Should().Throw<ArgumentNullException>();
    }

    private static ExpenseCategory BuildCategory(
        string code,
        string name,
        bool isActive = true) =>
        new()
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = name,
            IsActive = isActive,
            CreatedAt = DateTime.UtcNow,
            RowVersion = []
        };
}
