using ERP.Application.Abstractions.AI;
using ERP.Application.Common;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.AI;
using ERP.Application.Repositories.AI;
using ERP.Application.Repositories.Audit;
using ERP.Application.Services.Implementations.AI;
using ERP.Application.Services.Interfaces.AI;
using ERP.Domain.Entities.AI;
using ERP.Domain.Entities.Audit;
using ERP.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ERP.UnitTests;

public class AiJobProcessorTests
{
    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);
    }

    private readonly Mock<IAiRequestRepository> _requests = new();
    private readonly Mock<IAuditLogRepository> _audit = new();
    private readonly Mock<IAiContextBuilder> _builder = new();
    private readonly Mock<IAiAnalysisExecutor> _executor = new();
    private readonly Mock<IAiProvider> _provider = new();

    private AiJobProcessor Create()
    {
        _provider.SetupGet(p => p.Name).Returns("Fake");
        return new AiJobProcessor(
            _requests.Object, _audit.Object, _builder.Object, _executor.Object, _provider.Object,
            new FixedClock(), NullLogger<AiJobProcessor>.Instance);
    }

    private AIRequest QueueJob()
    {
        var job = new AIRequest
        {
            RequestedBy = Guid.NewGuid(),
            RequestType = AiJobTypes.ReportSummary,
            Status = AIRequestStatus.Processing,
            InputSummary = new AiJobParameters(ReportType: "ProfitAndLoss").ToJson()
        };
        _requests.Setup(r => r.ClaimNextPendingAsync(It.IsAny<CancellationToken>())).ReturnsAsync(job.Id);
        _requests.Setup(r => r.GetForUpdateAsync(job.Id, It.IsAny<CancellationToken>())).ReturnsAsync(job);
        return job;
    }

    private static AiContext SomeContext() => AiTestData.Context(100m);

    [Fact]
    public async Task NothingQueued_ReturnsFalse()
    {
        _requests.Setup(r => r.ClaimNextPendingAsync(It.IsAny<CancellationToken>())).ReturnsAsync((Guid?)null);

        (await Create().ProcessNextAsync()).Should().BeFalse();

        _requests.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Success_StoresResultWithExpiry_AndCompletesJob()
    {
        var job = QueueJob();
        AIResult? stored = null;
        _requests.Setup(r => r.AddResultAsync(It.IsAny<AIResult>(), It.IsAny<CancellationToken>()))
            .Callback<AIResult, CancellationToken>((result, _) => stored = result).Returns(Task.CompletedTask);
        _builder.Setup(b => b.BuildAsync(AiJobTypes.ReportSummary, It.IsAny<AiJobParameters>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GenericResult<AiContext>.Success(SomeContext()));
        _executor.Setup(e => e.ExecuteAsync(job.Id, It.IsAny<AiContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GenericResult<AiResultDto>.Success(new AiResultDto { JobId = job.Id, Type = job.RequestType }));

        (await Create().ProcessNextAsync()).Should().BeTrue();

        job.Status.Should().Be(AIRequestStatus.Completed);
        job.CompletedAt.Should().NotBeNull();
        job.Provider.Should().Be("Fake");
        stored!.AIRequestId.Should().Be(job.Id);
        stored.ExpiresAt.Should().Be(new DateTime(2026, 11, 28, 10, 0, 0, DateTimeKind.Utc).Add(AiJobProcessor.ResultRetention));
        _requests.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProviderFailure_MarksJobFailed_WithoutResult()
    {
        var job = QueueJob();
        _builder.Setup(b => b.BuildAsync(It.IsAny<string>(), It.IsAny<AiJobParameters>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GenericResult<AiContext>.Success(SomeContext()));
        _executor.Setup(e => e.ExecuteAsync(It.IsAny<Guid>(), It.IsAny<AiContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GenericResult<AiResultDto>.Failure(AiErrors.ProviderUnavailable));

        await Create().ProcessNextAsync();

        job.Status.Should().Be(AIRequestStatus.Failed);
        job.ErrorMessage.Should().Be(AiErrors.ProviderUnavailable);
        _requests.Verify(r => r.AddResultAsync(It.IsAny<AIResult>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ContextFailure_MarksJobFailed_AndDoesNotCallAi()
    {
        var job = QueueJob();
        _builder.Setup(b => b.BuildAsync(It.IsAny<string>(), It.IsAny<AiJobParameters>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GenericResult<AiContext>.Failure("REPORT_INVALID_PERIOD"));

        await Create().ProcessNextAsync();

        job.Status.Should().Be(AIRequestStatus.Failed);
        job.ErrorMessage.Should().Be("REPORT_INVALID_PERIOD");
        _executor.Verify(e => e.ExecuteAsync(It.IsAny<Guid>(), It.IsAny<AiContext>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UnexpectedException_MarksJobFailed_AndWorkerKeepsGoing()
    {
        var job = QueueJob();
        _builder.Setup(b => b.BuildAsync(It.IsAny<string>(), It.IsAny<AiJobParameters>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"));

        (await Create().ProcessNextAsync()).Should().BeTrue();

        job.Status.Should().Be(AIRequestStatus.Failed);
        job.ErrorMessage.Should().Be(AiJobErrors.InternalError);
        _audit.Verify(a => a.AddAsync(It.Is<AuditLog>(l => l.Action == "AiJobFailed"), It.IsAny<CancellationToken>()), Times.Once);
    }
}
