namespace ERP.Application.Common.Errors;

public static class TimesheetErrors
{
    public const string NotFound = "Timesheet.NotFound";

    public const string EmployeeNotFound = "Timesheet.EmployeeNotFound";
    public const string EmployeeNotActive = "Timesheet.EmployeeNotActive";

    public const string TaskNotFound = "Timesheet.TaskNotFound";
    public const string TaskNotAssignedToEmployee =
        "Timesheet.TaskNotAssignedToEmployee";

    public const string InvalidHours = "Timesheet.InvalidHours";
    public const string InvalidDateRange = "Timesheet.InvalidDateRange";

    public const string InvalidStatus = "Timesheet.InvalidStatus";
    public const string CannotUpdateNonDraft =
        "Timesheet.CannotUpdateNonDraft";

    public const string CannotSubmitNonDraft =
        "Timesheet.CannotSubmitNonDraft";

    public const string CannotReviewNonSubmitted =
        "Timesheet.CannotReviewNonSubmitted";

    public const string InvalidVersion = "Timesheet.InvalidVersion";
    public const string VersionConflict = "Timesheet.VersionConflict";

    public const string InvalidPagination = "Timesheet.InvalidPagination";
    public const string InvalidSort = "Timesheet.InvalidSort";

    public const string Forbidden = "Timesheet.Forbidden";
    public const string CannotSelfReview = "Timesheet.CannotSelfReview";
}