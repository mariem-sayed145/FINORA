using ERP.Application.Common;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Reports;
using ERP.Application.Services.Implementations.AI;
using ERP.Application.Services.Interfaces.Reports;
using FluentAssertions;
using Moq;

namespace ERP.UnitTests;

public class AiContextBuilderTests
{
    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);
    }

    private readonly Mock<IReportServices> _reports = new();

    private AiContextBuilder Create() => new(_reports.Object, new FixedClock());

    [Fact]
    public async Task FinancialAnalysis_UsesReportNumbersAsFacts()
    {
        _reports.Setup(r => r.GetProfitAndLossAsync(It.IsAny<GetProfitAndLossQueryDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GenericResult<ProfitAndLossDto>.Success(new ProfitAndLossDto
            {
                From = new DateOnly(2026, 7, 1),
                To = new DateOnly(2026, 9, 30),
                RevenueTotal = 1000m,
                ExpenseTotal = 400m,
                NetProfit = 600m
            }));
        _reports.Setup(r => r.GetFinancialKpisAsync(It.IsAny<GetFinancialKpisQueryDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GenericResult<FinancialKpisDto>.Success(new FinancialKpisDto
            {
                OutstandingReceivables = 250m,
                OverdueAmount = 50m,
                CashPosition = 800m,
                CollectionRate = null,
                Unavailable = ["CollectionRate"]
            }));

        var result = await Create().BuildAsync(
            AiJobTypes.FinancialAnalysis, new AiJobParameters(new DateOnly(2026, 7, 1), new DateOnly(2026, 9, 30)));

        result.IsSuccess.Should().BeTrue();
        result.Data!.Facts.Select(f => f.Value).Should().Contain([1000m, 400m, 600m, 250m, 50m, 800m]);
        result.Data.Facts.Should().NotContain(f => f.Label.Contains("Collection rate"));
        result.Data.Limitations.Should().ContainSingle().Which.Should().Contain("CollectionRate");
    }

    [Fact]
    public async Task CashFlow_EstimateIsAverageDailyNetTimesHorizon()
    {
        _reports.Setup(r => r.GetCashFlowAsync(It.IsAny<GetCashFlowQueryDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GenericResult<CashFlowReportDto>.Success(new CashFlowReportDto
            {
                From = new DateOnly(2026, 8, 30),
                To = new DateOnly(2026, 11, 28),
                Inflow = 1000m,
                Outflow = 100m,
                Net = 900m
            }));

        var result = await Create().BuildAsync(AiJobTypes.CashFlowForecast, new AiJobParameters(HorizonDays: 30));

        result.Data!.Facts.Should().Contain(f => f.Label == "Average daily net" && f.Value == 10m);
        result.Data.Facts.Should().Contain(f => f.Label.StartsWith("Estimated net cash flow") && f.Value == 300m);
    }

    [Fact]
    public async Task ReportFailure_IsPassedOn()
    {
        _reports.Setup(r => r.GetProfitAndLossAsync(It.IsAny<GetProfitAndLossQueryDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GenericResult<ProfitAndLossDto>.Failure("REPORT_INVALID_PERIOD"));

        var result = await Create().BuildAsync(AiJobTypes.FinancialAnalysis, new AiJobParameters());

        result.Error.Should().Be("REPORT_INVALID_PERIOD");
    }
}
