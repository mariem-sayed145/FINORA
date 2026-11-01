namespace ERP.Application.Common.Errors;

public static class OpportunityErrors
{
    public const string LeadNotFound = "LEAD_NOT_FOUND";
    public const string LeadNotQualified = "LEAD_NOT_QUALIFIED";
    public const string ServiceNotFound = "SERVICE_NOT_FOUND";
    public const string ServiceInterestRequired = "SERVICE_INTEREST_REQUIRED";
    public const string NotFound = "OPPORTUNITY_NOT_FOUND";
    public const string VersionConflict = "OPPORTUNITY_VERSION_CONFLICT";
    public const string InvalidTransition = "OPPORTUNITY_INVALID_TRANSITION";
    public const string InvalidVersion = "OPPORTUNITY_INVALID_VERSION";
    public const string InvalidStage = "OPPORTUNITY_INVALID_STAGE";
    public const string WonRequirementsNotMet = "OPPORTUNITY_WON_REQUIREMENTS_NOT_MET";
    public const string ClientNotFound = "CLIENT_NOT_FOUND";
    public const string AlreadyConverted = "OPPORTUNITY_ALREADY_CONVERTED";
    public const string DuplicateClient = "DUPLICATE_CLIENT";
    public const string InvalidConversionRequest = "INVALID_CONVERSION_REQUEST";
}
