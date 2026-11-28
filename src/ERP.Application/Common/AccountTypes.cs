namespace ERP.Application.Common;

/// <summary>The five account classifications of the chart of accounts (spec section 22.1).</summary>
public static class AccountTypes
{
    public const string Asset = "Asset";
    public const string Liability = "Liability";
    public const string Equity = "Equity";
    public const string Revenue = "Revenue";
    public const string Expense = "Expense";

    public static readonly string[] All = [Asset, Liability, Equity, Revenue, Expense];

    /// <summary>Matches a value case-insensitively and returns it in its canonical spelling.</summary>
    public static bool TryNormalize(string? value, out string normalized)
    {
        normalized = All.FirstOrDefault(
            type => string.Equals(type, value?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
        return normalized.Length > 0;
    }
}
