namespace ERP.Application.Common;

/// <summary>The AI job types of spec section 28.</summary>
public static class AiJobTypes
{
    public const string FinancialAnalysis = "AiFinancialAnalysis";
    public const string AnomalyDetection = "AiAnomalyDetection";
    public const string CashFlowForecast = "AiCashFlowForecast";
    public const string ReportSummary = "AiReportSummary";

    public static readonly string[] All = [FinancialAnalysis, AnomalyDetection, CashFlowForecast, ReportSummary];
}
