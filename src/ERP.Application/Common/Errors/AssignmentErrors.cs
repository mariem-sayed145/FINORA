namespace ERP.Application.Common.Errors;

public static class AssignmentErrors
{
    public const string NotFound = "Assignment.NotFound";

    public const string NameRequired = "Assignment.NameRequired";
    public const string ContractRequired = "Assignment.ContractRequired";

    public const string ContractNotFound = "Assignment.ContractNotFound";
    public const string ContractNotActive = "Assignment.ContractNotActive";
    public const string ContractedServiceNotFound = "Assignment.ContractedServiceNotFound";

    public const string ManagerNotFound = "Assignment.ManagerNotFound";
    public const string ManagerNotActive = "Assignment.ManagerNotActive";

    public const string InvalidDates = "Assignment.InvalidDates";

    public const string InvalidVersion = "Assignment.InvalidVersion";
    public const string VersionConflict = "Assignment.VersionConflict";

    public const string CannotHold = "Assignment.CannotHold";
    public const string CannotResume = "Assignment.CannotResume";
    public const string CannotCancel = "Assignment.CannotCancel";
    public const string CannotComplete = "Assignment.CannotComplete";

    public const string IncompleteTasks = "Assignment.IncompleteTasks";
    public const string Forbidden = "Assignment.Forbidden";
}
