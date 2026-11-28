using System.Linq.Expressions;
using AutoMapper;
using ERP.Application.Common.Errors;
using ERP.Application.DTOs.BackgroundProcessing;
using ERP.Application.Mapping.BackgroundProcessing;
using ERP.Application.Repositories.BackgroundProcessing;
using ERP.Application.Services.Implementations.BackgroundProcessing;
using ERP.Domain.Entities.BackgroundProcessing;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ERP.JobTests;

/// <summary>
/// Unit tests for <see cref="BackgroundJobServices"/> covering endpoints
/// E191–E194 (SRS-FR-083, SRS-BG-001..007).
/// </summary>
public sealed class BackgroundJobServicesTests
{
    private readonly Mock<IBackgroundJobRepository> _repository = new(MockBehavior.Loose);
    private readonly IMapper _mapper;
    private readonly Guid _userId = Guid.NewGuid();

    public BackgroundJobServicesTests()
    {
        var config = new MapperConfiguration(
            cfg => cfg.AddProfile<BackgroundJobMappingProfile>(),
            NullLoggerFactory.Instance);
        _mapper = config.CreateMapper();
    }

    private BackgroundJobServices CreateSut() => new(_repository.Object, _mapper);

    // ---------- status translation (stored -> API) ----------

    [Theory]
    [InlineData("Pending", "Queued")]
    [InlineData("Processing", "Running")]
    [InlineData("Completed", "Succeeded")]
    [InlineData("Failed", "Failed")]
    [InlineData("Cancelled", "Cancelled")]
    public async Task GetByIdAsync_ShouldTranslateStoredStatusToApiName(
        string stored,
        string expected)
    {
        var job = BuildJob(stored);
        SetupGetById(job);

        var result = await CreateSut().GetByIdAsync(_userId, job.Id);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Status.Should().Be(expected);
    }

    // ---------- ownership scoping ----------

    [Fact]
    public async Task GetByIdAsync_ShouldHideAnotherUsersJobAsNotFound()
    {
        var job = BuildJob("Pending", owner: Guid.NewGuid());
        SetupGetById(job);

        var result = await CreateSut().GetByIdAsync(_userId, job.Id);

        result.Error.Should().Be(BackgroundJobErrors.NotFound);
    }

    [Fact]
    public async Task CancelAsync_ShouldHideAnotherUsersJobAsNotFound()
    {
        var job = BuildJob("Pending", owner: Guid.NewGuid());

        _repository
            .Setup(r => r.GetByIdForUpdateAsync(job.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(job);

        var result = await CreateSut().CancelAsync(_userId, job.Id);

        result.Error.Should().Be(BackgroundJobErrors.NotFound);
        _repository.Verify(
            r => r.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // ---------- E193 result ----------

    [Fact]
    public async Task GetResultAsync_ShouldReturnNotCompletedWhileRunning()
    {
        var job = BuildJob("Processing");
        SetupGetById(job);

        var result = await CreateSut().GetResultAsync(_userId, job.Id);

        result.Error.Should().Be(BackgroundJobErrors.NotCompleted);
    }

    [Fact]
    public async Task GetResultAsync_ShouldReturnNoResultWhenFailed()
    {
        var job = BuildJob("Failed");
        SetupGetById(job);

        var result = await CreateSut().GetResultAsync(_userId, job.Id);

        result.Error.Should().Be(BackgroundJobErrors.NoResultAvailable);
    }

    [Fact]
    public async Task GetResultAsync_ShouldReturnPayloadWhenCompleted()
    {
        var job = BuildJob("Completed");
        job.Payload = """{"total":42}""";
        job.CompletedAt = DateTime.UtcNow;
        SetupGetById(job);

        var result = await CreateSut().GetResultAsync(_userId, job.Id);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Result.Should().Be("""{"total":42}""");
    }

    // ---------- E194 cancel ----------

    [Theory]
    [InlineData("Pending")]
    [InlineData("Processing")]
    public async Task CancelAsync_ShouldCancelActiveJob(string stored)
    {
        var job = BuildJob(stored);
        SetupForUpdate(job);
        _repository.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await CreateSut().CancelAsync(_userId, job.Id);

        result.IsSuccess.Should().BeTrue();
        job.Status.Should().Be("Cancelled");
        job.CompletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task CancelAsync_ShouldRejectAlreadyFinishedJob()
    {
        var job = BuildJob("Completed");
        SetupForUpdate(job);

        var result = await CreateSut().CancelAsync(_userId, job.Id);

        result.Error.Should().Be(BackgroundJobErrors.AlreadyFinished);
    }

    [Fact]
    public async Task CancelAsync_ShouldBeIdempotentOnCancelledJob()
    {
        var job = BuildJob("Cancelled");
        SetupForUpdate(job);

        var result = await CreateSut().CancelAsync(_userId, job.Id);

        result.IsSuccess.Should().BeTrue();
        _repository.Verify(
            r => r.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // ---------- E191 list ----------

    [Fact]
    public async Task GetAllAsync_ShouldFilterByRequestingUser()
    {
        var mine = BuildJob("Pending");
        Expression<Func<BackgroundJob, bool>>? captured = null;

        _repository
            .Setup(r => r.GetAllAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Expression<Func<BackgroundJob, bool>>>(),
                It.IsAny<Func<IQueryable<BackgroundJob>, IOrderedQueryable<BackgroundJob>>>(),
                It.IsAny<CancellationToken>()))
            .Callback<int, int, Expression<Func<BackgroundJob, bool>>?,
                Func<IQueryable<BackgroundJob>, IOrderedQueryable<BackgroundJob>>?, CancellationToken>(
                (_, _, predicate, _, _) => captured = predicate)
            .ReturnsAsync(new ERP.Application.Common.Models.PaginatedList<BackgroundJob>(
                new List<BackgroundJob> { mine }, 1, 1, 10));

        var result = await CreateSut().GetAllAsync(_userId, new GetJobsQueryDto());

        result.Items.Should().ContainSingle();
        result.Items[0].Status.Should().Be("Queued");

        // The predicate must scope to the caller; another user's job cannot match.
        captured.Should().NotBeNull();
        var compiled = captured!.Compile();
        compiled(mine).Should().BeTrue();
        compiled(BuildJob("Pending", owner: Guid.NewGuid())).Should().BeFalse();
    }

    // ---------- constructor guard ----------

    [Fact]
    public void Constructor_ShouldThrowWhenDependenciesAreNull()
    {
        var actRepo = () => new BackgroundJobServices(null!, _mapper);
        var actMap = () => new BackgroundJobServices(_repository.Object, null!);

        actRepo.Should().Throw<ArgumentNullException>();
        actMap.Should().Throw<ArgumentNullException>();
    }

    // ---------- helpers ----------

    private void SetupGetById(BackgroundJob job)
    {
        _repository
            .Setup(r => r.GetByIdAsync(job.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(job);
    }

    private void SetupForUpdate(BackgroundJob job)
    {
        _repository
            .Setup(r => r.GetByIdForUpdateAsync(job.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(job);
    }

    private BackgroundJob BuildJob(string storedStatus, Guid? owner = null) => new()
    {
        Id = Guid.NewGuid(),
        RequestedByUserId = owner ?? _userId,
        JobType = "ReportGeneration",
        Status = storedStatus,
        Payload = "{}",
        CreatedAt = DateTime.UtcNow.AddMinutes(-5)
    };
}
