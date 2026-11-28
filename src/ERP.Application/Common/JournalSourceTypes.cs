namespace ERP.Application.Common;

/// <summary>Where a journal entry came from (SRS-ACC-009): a business transaction, or a manual entry.</summary>
public static class JournalSourceTypes
{
    public const string Invoice = "Invoice";
    public const string Payment = "Payment";
    public const string Expense = "Expense";
    public const string Manual = "Manual";

    public static readonly string[] All = [Invoice, Payment, Expense, Manual];

    public static bool TryNormalize(string? value, out string normalized)
    {
        normalized = All.FirstOrDefault(
            type => string.Equals(type, value?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
        return normalized.Length > 0;
    }
}
