using ERP.Application.Common.Errors;

namespace ERP.Application.Common.Idempotency;

public static class IdempotencyRules
{
    public const int MinimumKeyLength = 8;
    public const int MaximumKeyLength = 128;

    /// <summary>Until authentication exists every caller is the same user. TODO(auth): use the user id.</summary>
    public const string AnonymousScope = "anonymous";

    /// <summary>Returns null when the key is acceptable, otherwise the error code.</summary>
    public static string? Validate(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return IdempotencyErrors.KeyRequired;

        var length = key.Trim().Length;
        return length is < MinimumKeyLength or > MaximumKeyLength ? IdempotencyErrors.KeyInvalid : null;
    }
}
