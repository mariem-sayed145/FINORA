namespace ERP.Application.Common.Errors;

public static class ContractErrors
{
    public const string NotFound = "CONTRACT_NOT_FOUND";
    public const string ClientNotFound = "CONTRACT_CLIENT_NOT_FOUND";
    public const string ClientInactive = "CONTRACT_CLIENT_INACTIVE";
    public const string ServiceNotFound = "CONTRACT_SERVICE_NOT_FOUND";
    public const string ServiceInactive = "CONTRACT_SERVICE_INACTIVE";
    public const string InvalidDates = "CONTRACT_INVALID_DATES";
    public const string InvalidValue = "CONTRACT_INVALID_VALUE";
    public const string InvalidTransition = "CONTRACT_INVALID_TRANSITION";
    public const string InvalidVersion = "CONTRACT_INVALID_VERSION";
    public const string VersionConflict = "CONTRACT_VERSION_CONFLICT";
    public const string DuplicateContractService = "CONTRACT_SERVICE_DUPLICATE";
    public const string ContractedServiceNotFound = "CONTRACTED_SERVICE_NOT_FOUND";
    public const string ContractedServiceAlreadyExists = "CONTRACTED_SERVICE_ALREADY_EXISTS";
    public const string InvalidContractedServicePrice = "CONTRACTED_SERVICE_INVALID_PRICE";
    public const string ServicesRequired = "CONTRACT_SERVICES_REQUIRED";
    public const string TerminationReasonRequired = "CONTRACT_TERMINATION_REASON_REQUIRED";
    public const string OpenAssignmentsExist = "CONTRACTED_SERVICE_OPEN_ASSIGNMENTS";
    public const string InvalidHistoryRange = "CONTRACT_HISTORY_INVALID_RANGE";
    public const string CancellationReasonRequired = "CONTRACTED_SERVICE_CANCELLATION_REASON_REQUIRED";
}
