namespace ERP.Application.Common.Errors;

/// <summary>
/// Stable error codes returned by the expense category endpoints
/// (SRS-EXP-002, SRS-FR-047).
/// </summary>
public static class ExpenseCategoryErrors
{
    /// <summary>The requested category does not exist.</summary>
    public const string NotFound = "EXPENSE_CATEGORY_NOT_FOUND";

    /// <summary>A category with the same code already exists.</summary>
    public const string DuplicateCode = "EXPENSE_CATEGORY_DUPLICATE_CODE";

    /// <summary>A category with the same name already exists.</summary>
    public const string DuplicateName = "EXPENSE_CATEGORY_DUPLICATE_NAME";

    /// <summary>The supplied version token could not be decoded.</summary>
    public const string InvalidVersion = "EXPENSE_CATEGORY_INVALID_VERSION";

    /// <summary>The record was modified by someone else since it was read.</summary>
    public const string VersionConflict = "EXPENSE_CATEGORY_VERSION_CONFLICT";
}
