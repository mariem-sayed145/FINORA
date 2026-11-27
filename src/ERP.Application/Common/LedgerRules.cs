namespace ERP.Application.Common;

/// <summary>
/// Shared definitions of what counts as financial truth in the ledger.
/// Keep dashboards, reports and the accounting module on these same values (SRS AC-06 / AC-17).
/// </summary>
public static class LedgerRules
{
    /// <summary>
    /// Entry statuses that affect balances. A reversed entry stays here because its compensating
    /// entry is posted too, so the two net to zero. Draft entries never count.
    /// Posted-entry reversal policy is still TBD (BRP-01); revisit if it changes.
    /// </summary>
    public static readonly string[] EffectiveEntryStatuses = ["Posted", "Reversed"];

    public const string RevenueAccountType = "Revenue";

    public const string ExpenseAccountType = "Expense";

    /// <summary>Cash and bank accounts are the "11xx" range in the seeded chart of accounts (1100 Cash and Cash Equivalents).</summary>
    public const string CashAccountCodePrefix = "11";

    /// <summary>Accounts Receivable in the seeded chart of accounts (1200). Posting rules for it are still to be confirmed (E169).</summary>
    public const string ReceivableAccountCode = "1200";
}
