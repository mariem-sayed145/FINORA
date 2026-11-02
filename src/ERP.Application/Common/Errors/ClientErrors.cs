namespace ERP.Application.Common.Errors;

public static class ClientErrors
{
    public const string NotFound = "CLIENT_NOT_FOUND";
    public const string NameRequired = "CLIENT_NAME_REQUIRED";
    public const string Duplicate = "DUPLICATE_CLIENT";
    public const string OriginOpportunityNotFound = "ORIGIN_OPPORTUNITY_NOT_FOUND";
    public const string OriginOpportunityNotWon = "ORIGIN_OPPORTUNITY_NOT_WON";
    public const string OriginOpportunityAlreadyConverted = "ORIGIN_OPPORTUNITY_ALREADY_CONVERTED";
    public const string InvalidVersion = "CLIENT_INVALID_VERSION";
    public const string VersionConflict = "CLIENT_VERSION_CONFLICT";
    public const string InvalidTransition = "CLIENT_INVALID_TRANSITION";
    public const string HasHistory = "CLIENT_HAS_HISTORY";
}
