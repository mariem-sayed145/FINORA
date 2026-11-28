namespace ERP.Application.Common.Errors;

/// <summary>
/// Stable error codes returned by the background job endpoints
/// (SRS-FR-083, SRS-BG-001..007).
/// </summary>
public static class BackgroundJobErrors
{
    /// <summary>The requested job does not exist, or belongs to another user.</summary>
    public const string NotFound = "JOB_NOT_FOUND";

    /// <summary>The job has not finished yet, so no result can be returned.</summary>
    public const string NotCompleted = "JOB_NOT_COMPLETED";

    /// <summary>The job failed or was cancelled, so there is no result to return.</summary>
    public const string NoResultAvailable = "JOB_NO_RESULT_AVAILABLE";

    /// <summary>The job already reached a terminal state and cannot be cancelled.</summary>
    public const string AlreadyFinished = "JOB_ALREADY_FINISHED";
}
