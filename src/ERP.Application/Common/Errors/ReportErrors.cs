namespace ERP.Application.Common.Errors;

public static class ReportErrors
{
    public const string PeriodRequired = "REPORT_PERIOD_REQUIRED";
    public const string InvalidPeriod = "REPORT_INVALID_PERIOD";
    public const string PeriodTooLong = "REPORT_PERIOD_TOO_LONG";
    public const string InvalidGroupBy = "REPORT_INVALID_GROUP_BY";
    public const string InvalidAccountType = "REPORT_INVALID_ACCOUNT_TYPE";
    public const string TrialBalanceParametersInvalid = "REPORT_TRIAL_BALANCE_PARAMETERS_INVALID";
    public const string InvalidSort = "REPORT_INVALID_SORT";
    public const string InvalidPaging = "REPORT_INVALID_PAGING";
    public const string EmployeeNotFound = "REPORT_EMPLOYEE_NOT_FOUND";
    public const string Forbidden = "REPORT_FORBIDDEN";
}
