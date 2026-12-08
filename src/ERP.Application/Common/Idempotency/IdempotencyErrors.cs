namespace ERP.Application.Common.Idempotency;

public static class IdempotencyErrors
{
    public const string AuthenticatedUserRequired = "IDEMPOTENCY_AUTHENTICATED_USER_REQUIRED";
    /// <summary>The Idempotency-Key header is missing on a command that requires it (400).</summary>
    public const string KeyRequired = "IDEMPOTENCY_KEY_REQUIRED";

    /// <summary>The key is shorter than 8 or longer than 128 characters (400).</summary>
    public const string KeyInvalid = "IDEMPOTENCY_KEY_INVALID";

    /// <summary>The same key was already used with a different request (409).</summary>
    public const string KeyReused = "IDEMPOTENCY_KEY_REUSED";

    /// <summary>The same key is being processed right now by another request (409).</summary>
    public const string InProgress = "IDEMPOTENCY_KEY_IN_PROGRESS";
}
