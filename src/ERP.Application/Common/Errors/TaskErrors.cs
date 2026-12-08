namespace ERP.Application.Common.Errors;

public static class TaskErrors
{
    public const string NotFound = "Task.NotFound";
    public const string AssignmentNotFound = "Task.AssignmentNotFound";
    public const string AssignmentNotActive = "Task.AssignmentNotActive";
    public const string ContractNotActive = "Task.ContractNotActive";

    public const string EmployeeNotFound = "Task.EmployeeNotFound";
    public const string EmployeeNotActive = "Task.EmployeeNotActive";

    public const string TitleRequired = "Task.TitleRequired";
    public const string InvalidDeadline = "Task.InvalidDeadline";
    public const string DeadlineOutsideAssignment = "Task.DeadlineOutsideAssignment";

    public const string CannotUpdateClosedTask = "Task.CannotUpdateClosedTask";
    public const string InvalidStatusTransition = "Task.InvalidStatusTransition";

    public const string InvalidVersion = "Task.InvalidVersion";
    public const string VersionConflict = "Task.VersionConflict";

    public const string InvalidPagination = "Task.InvalidPagination";
    public const string InvalidSort = "Task.InvalidSort";
    public const string InvalidFilter = "Task.InvalidFilter";
    public const string Forbidden = "Task.Forbidden";
}