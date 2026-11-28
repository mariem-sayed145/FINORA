using ERP.Application.Common;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Reports;
using ERP.Application.Services.Interfaces.AI;
using ERP.Application.Services.Interfaces.Reports;

namespace ERP.Application.Services.Implementations.AI;

public class AiContextBuilder : IAiContextBuilder
{
    private const int HistoryDays = 90;
    private const int MaximumBreakdownRows = 10;

    private readonly IReportServices _reports;
    private readonly TimeProvider _clock;

    public AiContextBuilder(IReportServices reports, TimeProvider clock)
    {
        _reports = reports;
        _clock = clock;
    }

    public Task<GenericResult<AiContext>> BuildAsync(
        string jobType,
        AiJobParameters parameters,
        CancellationToken cancellationToken = default) => jobType switch
    {
        AiJobTypes.FinancialAnalysis => FinancialAnalysisAsync(parameters, cancellationToken),
        AiJobTypes.AnomalyDetection => AnomalyAsync(parameters, cancellationToken),
        AiJobTypes.CashFlowForecast => CashFlowAsync(parameters, cancellationToken),
        AiJobTypes.ReportSummary => ReportSummaryAsync(parameters, cancellationToken),
        _ => Task.FromResult(GenericResult<AiContext>.Failure(AiJobErrors.InvalidType))
    };

    private async Task<GenericResult<AiContext>> FinancialAnalysisAsync(AiJobParameters p, CancellationToken ct)
    {
        var profit = await _reports.GetProfitAndLossAsync(new GetProfitAndLossQueryDto { From = p.From, To = p.To }, ct);
        if (profit.IsFailure || profit.Data is null)
            return GenericResult<AiContext>.Failure(profit.Error ?? AiJobErrors.InternalError);

        var kpis = await _reports.GetFinancialKpisAsync(new GetFinancialKpisQueryDto { From = p.From, To = p.To }, ct);
        if (kpis.IsFailure || kpis.Data is null)
            return GenericResult<AiContext>.Failure(kpis.Error ?? AiJobErrors.InternalError);

        var pl = profit.Data;
        var k = kpis.Data;
        var reference = $"{pl.From:yyyy-MM-dd}..{pl.To:yyyy-MM-dd}";

        var facts = new List<AiFact>
        {
            new("Total revenue", pl.RevenueTotal, "ProfitAndLoss", reference),
            new("Total expenses", pl.ExpenseTotal, "ProfitAndLoss", reference),
            new("Net profit", pl.NetProfit, "ProfitAndLoss", reference),
            new("Outstanding receivables", k.OutstandingReceivables, "FinancialKpis", reference),
            new("Overdue amount", k.OverdueAmount, "FinancialKpis", reference),
            new("Cash position", k.CashPosition, "FinancialKpis", reference)
        };

        if (k.CollectionRate is { } rate)
            facts.Add(new AiFact("Collection rate (percent)", rate, "FinancialKpis", reference));

        var limitations = k.Unavailable.Select(name => $"{name} could not be calculated for this scope.").ToList();

        return GenericResult<AiContext>.Success(new AiContext(
            AiJobTypes.FinancialAnalysis, facts, pl.From, pl.To, p.Question, limitations));
    }

    private async Task<GenericResult<AiContext>> AnomalyAsync(AiJobParameters p, CancellationToken ct)
    {
        var report = await _reports.GetExpenseReportAsync(new GetExpenseReportQueryDto
        {
            From = p.From,
            To = p.To,
            CategoryId = p.CategoryId,
            ContractId = p.ContractId,
            GroupBy = "Category"
        }, ct);

        if (report.IsFailure || report.Data is null)
            return GenericResult<AiContext>.Failure(report.Error ?? AiJobErrors.InternalError);

        var data = report.Data;
        var reference = $"{data.From:yyyy-MM-dd}..{data.To:yyyy-MM-dd}";
        var facts = new List<AiFact> { new("Total expenses", data.TotalExpenses, "ExpenseReport", reference) };

        foreach (var row in data.Breakdown.OrderByDescending(item => item.Amount).Take(MaximumBreakdownRows))
        {
            facts.Add(new AiFact($"Expenses - {row.Label}", row.Amount, "ExpenseReport", reference));

            if (data.TotalExpenses > 0)
            {
                var share = Math.Round(row.Amount / data.TotalExpenses * 100m, 1, MidpointRounding.AwayFromZero);
                facts.Add(new AiFact($"Share of total - {row.Label} (percent)", share, "ExpenseReport", reference));
            }
        }

        var limitations = new List<string>
        {
            "This version compares expense totals per category. It does not flag single expenses (the detection approach is not decided yet)."
        };

        return GenericResult<AiContext>.Success(new AiContext(
            AiJobTypes.AnomalyDetection, facts, data.From, data.To, null, limitations));
    }

    private async Task<GenericResult<AiContext>> CashFlowAsync(AiJobParameters p, CancellationToken ct)
    {
        var horizon = p.HorizonDays ?? 60;
        var to = DateOnly.FromDateTime(_clock.GetUtcNow().UtcDateTime);
        var from = to.AddDays(-HistoryDays);

        var report = await _reports.GetCashFlowAsync(new GetCashFlowQueryDto { From = from, To = to, GroupBy = "Month" }, ct);
        if (report.IsFailure || report.Data is null)
            return GenericResult<AiContext>.Failure(report.Error ?? AiJobErrors.InternalError);

        var data = report.Data;
        var reference = $"{data.From:yyyy-MM-dd}..{data.To:yyyy-MM-dd}";

        var averageDailyNet = Math.Round(data.Net / HistoryDays, 2, MidpointRounding.AwayFromZero);
        var projectedNet = Math.Round(averageDailyNet * horizon, 2, MidpointRounding.AwayFromZero);

        var facts = new List<AiFact>
        {
            new($"Inflow, last {HistoryDays} days", data.Inflow, "CashFlowReport", reference),
            new($"Outflow, last {HistoryDays} days", data.Outflow, "CashFlowReport", reference),
            new($"Net cash flow, last {HistoryDays} days", data.Net, "CashFlowReport", reference),
            new("Average daily net", averageDailyNet, "Estimate", reference),
            new($"Estimated net cash flow, next {horizon} days", projectedNet, "Estimate", reference)
        };

        foreach (var point in data.Series.Take(6))
            facts.Add(new AiFact($"Net cash flow, {point.Period}", point.Net, "CashFlowReport", reference));

        var limitations = new List<string>
        {
            $"The next {horizon} days are an estimate: the average daily net of the last {HistoryDays} days times {horizon}. Invoices and payments due in the future are not used."
        };

        return GenericResult<AiContext>.Success(new AiContext(
            AiJobTypes.CashFlowForecast, facts, data.From, data.To, null, limitations));
    }

    private async Task<GenericResult<AiContext>> ReportSummaryAsync(AiJobParameters p, CancellationToken ct)
    {
        var facts = new List<AiFact>();
        DateOnly from;
        DateOnly to;

        switch (p.ReportType)
        {
            case "ProfitAndLoss":
            {
                var report = await _reports.GetProfitAndLossAsync(new GetProfitAndLossQueryDto { From = p.From, To = p.To }, ct);
                if (report.IsFailure || report.Data is null)
                    return GenericResult<AiContext>.Failure(report.Error ?? AiJobErrors.InternalError);

                var data = report.Data;
                from = data.From;
                to = data.To;
                var reference = $"{from:yyyy-MM-dd}..{to:yyyy-MM-dd}";
                facts.Add(new AiFact("Total revenue", data.RevenueTotal, "ProfitAndLoss", reference));
                facts.Add(new AiFact("Total expenses", data.ExpenseTotal, "ProfitAndLoss", reference));
                facts.Add(new AiFact("Net profit", data.NetProfit, "ProfitAndLoss", reference));
                break;
            }
            case "Expenses":
            {
                var report = await _reports.GetExpenseReportAsync(new GetExpenseReportQueryDto { From = p.From, To = p.To, GroupBy = "Category" }, ct);
                if (report.IsFailure || report.Data is null)
                    return GenericResult<AiContext>.Failure(report.Error ?? AiJobErrors.InternalError);

                var data = report.Data;
                from = data.From;
                to = data.To;
                var reference = $"{from:yyyy-MM-dd}..{to:yyyy-MM-dd}";
                facts.Add(new AiFact("Total expenses", data.TotalExpenses, "ExpenseReport", reference));
                foreach (var row in data.Breakdown.OrderByDescending(item => item.Amount).Take(MaximumBreakdownRows))
                    facts.Add(new AiFact($"Expenses - {row.Label}", row.Amount, "ExpenseReport", reference));
                break;
            }
            case "CashFlow":
            {
                var report = await _reports.GetCashFlowAsync(new GetCashFlowQueryDto { From = p.From, To = p.To, GroupBy = "Month" }, ct);
                if (report.IsFailure || report.Data is null)
                    return GenericResult<AiContext>.Failure(report.Error ?? AiJobErrors.InternalError);

                var data = report.Data;
                from = data.From;
                to = data.To;
                var reference = $"{from:yyyy-MM-dd}..{to:yyyy-MM-dd}";
                facts.Add(new AiFact("Inflow", data.Inflow, "CashFlowReport", reference));
                facts.Add(new AiFact("Outflow", data.Outflow, "CashFlowReport", reference));
                facts.Add(new AiFact("Net cash flow", data.Net, "CashFlowReport", reference));
                break;
            }
            case "FinancialKpis":
            {
                var report = await _reports.GetFinancialKpisAsync(new GetFinancialKpisQueryDto { From = p.From, To = p.To }, ct);
                if (report.IsFailure || report.Data is null)
                    return GenericResult<AiContext>.Failure(report.Error ?? AiJobErrors.InternalError);

                var data = report.Data;
                from = p.From ?? default;
                to = p.To ?? default;
                var reference = $"{from:yyyy-MM-dd}..{to:yyyy-MM-dd}";
                facts.Add(new AiFact("Total revenue", data.TotalRevenue, "FinancialKpis", reference));
                facts.Add(new AiFact("Total expenses", data.TotalExpenses, "FinancialKpis", reference));
                facts.Add(new AiFact("Net profit", data.NetProfit, "FinancialKpis", reference));
                facts.Add(new AiFact("Outstanding receivables", data.OutstandingReceivables, "FinancialKpis", reference));
                facts.Add(new AiFact("Overdue amount", data.OverdueAmount, "FinancialKpis", reference));
                facts.Add(new AiFact("Cash position", data.CashPosition, "FinancialKpis", reference));
                if (data.CollectionRate is { } rate)
                    facts.Add(new AiFact("Collection rate (percent)", rate, "FinancialKpis", reference));
                break;
            }
            default:
                return GenericResult<AiContext>.Failure(AiJobErrors.InvalidReportType);
        }

        return GenericResult<AiContext>.Success(new AiContext(
            AiJobTypes.ReportSummary, facts, from, to, null,
            ["The summary only restates the figures of the selected report."]));
    }
}
