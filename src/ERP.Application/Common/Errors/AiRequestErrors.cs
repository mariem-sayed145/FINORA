namespace ERP.Application.Common.Errors;

/// <summary>Error codes returned by AI request and result operations.</summary>
public static class AiRequestErrors
{
    /// <summary>The Gemini provider is unavailable or not configured.</summary>
    public const string ProviderUnavailable = "AI_PROVIDER_UNAVAILABLE";

    /// <summary>The requested AI job was not found for the current caller.</summary>
    public const string NotFound = "AI_JOB_NOT_FOUND";

    /// <summary>The requested job has not completed.</summary>
    public const string NotCompleted = "JOB_NOT_COMPLETED";

    /// <summary>The completed job has no readable result.</summary>
    public const string NoResult = "JOB_NO_RESULT_AVAILABLE";
}
