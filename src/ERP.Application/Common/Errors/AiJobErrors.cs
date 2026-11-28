namespace ERP.Application.Common.Errors;

public static class AiJobErrors
{
    public const string PeriodRequired = "AI_PERIOD_REQUIRED";
    public const string InvalidPeriod = "AI_INVALID_PERIOD";
    public const string PeriodTooLong = "AI_PERIOD_TOO_LONG";
    public const string InvalidAnalysisType = "AI_INVALID_ANALYSIS_TYPE";
    public const string InvalidHorizon = "AI_INVALID_HORIZON";
    public const string InvalidReportType = "AI_INVALID_REPORT_TYPE";
    public const string ReportJobNotSupported = "AI_REPORT_JOB_NOT_SUPPORTED";
    public const string InvalidType = "AI_INVALID_TYPE";
    public const string InvalidStatus = "AI_INVALID_STATUS";
    public const string InvalidPaging = "AI_INVALID_PAGING";
    public const string JobNotFound = "AI_JOB_NOT_FOUND";
    public const string JobNotCompleted = "JOB_NOT_COMPLETED";
    public const string ResultExpired = "AI_RESULT_EXPIRED";
    public const string InternalError = "AI_JOB_INTERNAL_ERROR";
}
