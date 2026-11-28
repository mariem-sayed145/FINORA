using System.Text.Json;
using ERP.Application.Abstractions.Identity;
using ERP.Application.Common;
using ERP.Application.Common.Errors;
using ERP.Application.DTOs.AI;
using ERP.Application.Repositories.AI;
using ERP.Application.Repositories.Audit;
using ERP.Application.Services.Implementations.AI;
using ERP.Domain.Entities.AI;
using ERP.Domain.Entities.Audit;
using ERP.Domain.Enums;
using FluentAssertions;
using Moq;

namespace ERP.UnitTests;

public class AiRequestServicesTests
{
    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);
    }

    private readonly Mock<IAiRequestRepository> _requests = new();
    private readonly Mock<IAuditLogRepository> _audit = new();
    private readonly Mock<ICurrentUser> _user = new();
    private readonly Guid _userId = Guid.NewGuid();

    private AiRequestServices Create()
    {
        _user.SetupGet(u => u.UserId).Returns(_userId);
        return new AiRequestServices(_requests.Object, _audit.Object, _user.Object, new FixedClock());
    }

    private static AiPeriodRequestDto Period(string from = "2026-07-01", string to = "2026-09-30") =>
        new() { From = DateOnly.Parse(from), To = DateOnly.Parse(to) };

    [Fact]
    public async Task FinancialAnalysis_Valid_QueuesJobAndAudits()
    {
        AIRequest? saved = null;
        AuditLog? audit = null;
        _requests.Setup(r => r.AddAsync(It.IsAny<AIRequest>(), It.IsAny<CancellationToken>()))
            .Callback<AIRequest, CancellationToken>((request, _) => saved = request).Returns(Task.CompletedTask);
        _audit.Setup(a => a.AddAsync(It.IsAny<AuditLog>(), It.IsAny<CancellationToken>()))
            .Callback<AuditLog, CancellationToken>((log, _) => audit = log).Returns(Task.CompletedTask);

        var result = await Create().RequestFinancialAnalysisAsync(new AiFinancialAnalysisRequestDto
        {
            Period = Period(),
            Question = "Why did profit fall?"
        });

        result.IsSuccess.Should().BeTrue();
        result.Data!.Status.Should().Be("Queued");
        result.Data.Type.Should().Be(AiJobTypes.FinancialAnalysis);
        result.Data.StatusUrl.Should().Be($"/api/v1/ai/jobs/{result.Data.JobId}");

        saved!.Status.Should().Be(AIRequestStatus.Pending);
        saved.RequestedBy.Should().Be(_userId);
        saved.RequestType.Should().Be(AiJobTypes.FinancialAnalysis);

        audit!.Action.Should().Be("AiRequestSubmitted");
        audit.NewValues.Should().NotContain("Why did profit fall");
        _requests.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(null, "2026-09-30", AiJobErrors.PeriodRequired)]
    [InlineData("2026-10-01", "2026-09-30", AiJobErrors.InvalidPeriod)]
    [InlineData("2020-01-01", "2026-09-30", AiJobErrors.PeriodTooLong)]
    public async Task Anomaly_BadPeriod_IsRejectedWithoutSaving(string? from, string to, string expected)
    {
        var result = await Create().RequestAnomalyDetectionAsync(new AiAnomalyDetectionRequestDto
        {
            From = from is null ? null : DateOnly.Parse(from),
            To = DateOnly.Parse(to)
        });

        result.Error.Should().Be(expected);
        _requests.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task FinancialAnalysis_UnknownType_IsRejected()
    {
        var result = await Create().RequestFinancialAnalysisAsync(new AiFinancialAnalysisRequestDto
        {
            AnalysisType = "Nonsense",
            Period = Period()
        });

        result.Error.Should().Be(AiJobErrors.InvalidAnalysisType);
    }

    [Theory]
    [InlineData(45, false)]
    [InlineData(30, true)]
    [InlineData(60, true)]
    [InlineData(90, true)]
    public async Task CashFlow_OnlyAllowedHorizons(int horizon, bool accepted)
    {
        var result = await Create().RequestCashFlowForecastAsync(new AiCashFlowForecastRequestDto { HorizonDays = horizon });

        result.IsSuccess.Should().Be(accepted);
        if (!accepted)
            result.Error.Should().Be(AiJobErrors.InvalidHorizon);
    }

    [Fact]
    public async Task ReportSummary_ReportJobId_IsNotSupportedYet()
    {
        var result = await Create().RequestReportSummaryAsync(new AiReportSummaryRequestDto { ReportJobId = Guid.NewGuid() });

        result.Error.Should().Be(AiJobErrors.ReportJobNotSupported);
    }

    [Fact]
    public async Task ReportSummary_UnknownReport_IsRejected()
    {
        var result = await Create().RequestReportSummaryAsync(new AiReportSummaryRequestDto
        {
            ReportType = "Secrets",
            Parameters = Period()
        });

        result.Error.Should().Be(AiJobErrors.InvalidReportType);
    }

    [Fact]
    public async Task GetJob_OfAnotherUser_LooksMissing()
    {
        var job = new AIRequest { RequestedBy = Guid.NewGuid(), RequestType = AiJobTypes.CashFlowForecast };
        _requests.Setup(r => r.GetAsync(job.Id, It.IsAny<CancellationToken>())).ReturnsAsync(job);

        var result = await Create().GetJobAsync(job.Id);

        result.Error.Should().Be(AiJobErrors.JobNotFound);
    }

    [Theory]
    [InlineData(AIRequestStatus.Pending, "Queued")]
    [InlineData(AIRequestStatus.Processing, "Running")]
    [InlineData(AIRequestStatus.Completed, "Succeeded")]
    [InlineData(AIRequestStatus.Failed, "Failed")]
    public async Task GetJob_MapsStatus(AIRequestStatus status, string expected)
    {
        var job = new AIRequest { RequestedBy = _userId, RequestType = AiJobTypes.CashFlowForecast, Status = status };
        _requests.Setup(r => r.GetAsync(job.Id, It.IsAny<CancellationToken>())).ReturnsAsync(job);

        var result = await Create().GetJobAsync(job.Id);

        result.Data!.Status.Should().Be(expected);
    }

    [Fact]
    public async Task GetResult_WhileNotCompleted_IsConflict()
    {
        var job = new AIRequest { RequestedBy = _userId, Status = AIRequestStatus.Processing };
        _requests.Setup(r => r.GetAsync(job.Id, It.IsAny<CancellationToken>())).ReturnsAsync(job);

        var result = await Create().GetResultAsync(job.Id);

        result.Error.Should().Be(AiJobErrors.JobNotCompleted);
    }

    [Fact]
    public async Task GetResult_Completed_ReturnsStoredResult()
    {
        var job = new AIRequest { RequestedBy = _userId, Status = AIRequestStatus.Completed };
        var stored = new AiResultDto { JobId = job.Id, Type = AiJobTypes.ReportSummary };
        _requests.Setup(r => r.GetAsync(job.Id, It.IsAny<CancellationToken>())).ReturnsAsync(job);
        _requests.Setup(r => r.GetResultAsync(job.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new AIResult
        {
            AIRequestId = job.Id,
            ResultJson = JsonSerializer.Serialize(stored, AiJobParameters.Json),
            ExpiresAt = new DateTime(2026, 12, 28, 0, 0, 0, DateTimeKind.Utc)
        });

        var result = await Create().GetResultAsync(job.Id);

        result.IsSuccess.Should().BeTrue();
        result.Data!.JobId.Should().Be(job.Id);
    }

    [Fact]
    public async Task GetResult_Expired_IsReported()
    {
        var job = new AIRequest { RequestedBy = _userId, Status = AIRequestStatus.Completed };
        _requests.Setup(r => r.GetAsync(job.Id, It.IsAny<CancellationToken>())).ReturnsAsync(job);
        _requests.Setup(r => r.GetResultAsync(job.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new AIResult
        {
            AIRequestId = job.Id,
            ResultJson = "{}",
            ExpiresAt = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc)
        });

        var result = await Create().GetResultAsync(job.Id);

        result.Error.Should().Be(AiJobErrors.ResultExpired);
    }

    [Theory]
    [InlineData("Bogus", null, AiJobErrors.InvalidType)]
    [InlineData(null, "Bogus", AiJobErrors.InvalidStatus)]
    public async Task GetJobs_BadFilters_AreRejected(string? type, string? status, string expected)
    {
        var result = await Create().GetJobsAsync(new GetAiJobsQueryDto { Type = type, Status = status });

        result.Error.Should().Be(expected);
    }
}
