namespace ERP.Application.Common.Errors;

public static class AiErrors
{
    /// <summary>The provider could not be used after the retries (SRS-ERR-503, details code AI_PROVIDER_UNAVAILABLE).</summary>
    public const string ProviderUnavailable = "AI_PROVIDER_UNAVAILABLE";

    /// <summary>The provider answered with something that is not the expected JSON (SRS-ERR-502).</summary>
    public const string InvalidResponse = "AI_PROVIDER_INVALID_RESPONSE";

    /// <summary>The answer contained numbers that are not in the supplied facts and the policy is to reject.</summary>
    public const string OutputRejected = "AI_OUTPUT_REJECTED";
}
