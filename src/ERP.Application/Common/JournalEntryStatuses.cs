namespace ERP.Application.Common;

/// <summary>Journal entry lifecycle (SRS-ACC-003): Draft, Posted, Reversed.</summary>
public static class JournalEntryStatuses
{
    public const string Draft = "Draft";
    public const string Posted = "Posted";
    public const string Reversed = "Reversed";

    public static readonly string[] All = [Draft, Posted, Reversed];

    /// <summary>Matches a value case-insensitively and returns it in its canonical spelling.</summary>
    public static bool TryNormalize(string? value, out string normalized)
    {
        normalized = All.FirstOrDefault(
            status => string.Equals(status, value?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
        return normalized.Length > 0;
    }
}
