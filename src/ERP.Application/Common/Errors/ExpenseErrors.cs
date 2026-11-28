namespace ERP.Application.Common.Errors;

/// <summary>
/// Stable error codes returned by the expense endpoints
/// (SRS-FR-046..050, SRS-EXP-001..006).
/// </summary>
public static class ExpenseErrors
{
    /// <summary>The requested expense does not exist.</summary>
    public const string NotFound = "EXPENSE_NOT_FOUND";

    /// <summary>The supplied category does not exist or is not active.</summary>
    public const string CategoryNotActive = "EXPENSE_CATEGORY_NOT_ACTIVE";

    /// <summary>The amount must be greater than zero.</summary>
    public const string InvalidAmount = "EXPENSE_INVALID_AMOUNT";

    /// <summary>The expense date cannot be in the future.</summary>
    public const string FutureDate = "EXPENSE_FUTURE_DATE";

    /// <summary>The current state does not allow this transition.</summary>
    public const string InvalidTransition = "EXPENSE_INVALID_TRANSITION";

    /// <summary>A rejection reason is required to reject an expense.</summary>
    public const string RejectionReasonRequired = "EXPENSE_REJECTION_REASON_REQUIRED";

    /// <summary>Rejected expenses are read-only and cannot be updated.</summary>
    public const string RejectedReadOnly = "EXPENSE_REJECTED_READ_ONLY";

    /// <summary>The supplied version token could not be decoded.</summary>
    public const string InvalidVersion = "EXPENSE_INVALID_VERSION";

    /// <summary>The record was modified by someone else since it was read.</summary>
    public const string VersionConflict = "EXPENSE_VERSION_CONFLICT";

    /// <summary>An optional context link points to a record that does not exist.</summary>
    public const string InvalidContextLink = "EXPENSE_INVALID_CONTEXT_LINK";
}
