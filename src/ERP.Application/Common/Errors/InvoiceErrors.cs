namespace ERP.Application.Common.Errors;

/// <summary>
/// Stable error codes returned by the invoice endpoints
/// (SRS-FR-037..041, SRS-INV-001..013, BRU-02/03).
/// </summary>
public static class InvoiceErrors
{
    /// <summary>The requested invoice does not exist.</summary>
    public const string NotFound = "INVOICE_NOT_FOUND";

    /// <summary>A line amount is zero or negative.</summary>
    public const string InvalidAmount = "INVOICE_INVALID_AMOUNT";

    /// <summary>An invoice must contain at least one line.</summary>
    public const string NoLines = "INVOICE_NO_LINES";

    /// <summary>The discount exceeds subtotal + tax.</summary>
    public const string DiscountExceedsSubtotal = "INVOICE_DISCOUNT_EXCEEDS_SUBTOTAL";

    /// <summary>The operation requires a draft invoice; this invoice is already issued or cancelled.</summary>
    public const string NotDraft = "INVOICE_NOT_DRAFT";

    /// <summary>The referenced client does not exist or is inactive.</summary>
    public const string ClientNotFound = "INVOICE_CLIENT_NOT_FOUND";

    /// <summary>The referenced contract does not exist.</summary>
    public const string ContractNotFound = "INVOICE_CONTRACT_NOT_FOUND";

    /// <summary>The referenced contracted service does not exist.</summary>
    public const string ContractedServiceNotFound = "INVOICE_CONTRACTED_SERVICE_NOT_FOUND";

    /// <summary>The referenced assignment does not exist.</summary>
    public const string AssignmentNotFound = "INVOICE_ASSIGNMENT_NOT_FOUND";

    /// <summary>The referenced line does not belong to this invoice.</summary>
    public const string LineNotFound = "INVOICE_LINE_NOT_FOUND";

    /// <summary>Removing this line would leave the invoice without any line.</summary>
    public const string LastLineCannotBeRemoved = "INVOICE_LAST_LINE_CANNOT_BE_REMOVED";

    /// <summary>The due date cannot be earlier than the issue date.</summary>
    public const string DueDateBeforeIssueDate = "INVOICE_DUE_DATE_BEFORE_ISSUE_DATE";

    /// <summary>The supplied version token could not be decoded.</summary>
    public const string InvalidVersion = "INVOICE_INVALID_VERSION";

    /// <summary>The record was modified by someone else since it was read.</summary>
    public const string VersionConflict = "INVOICE_VERSION_CONFLICT";

    /// <summary>A cancellation or credit reason is required.</summary>
    public const string ReasonRequired = "INVOICE_REASON_REQUIRED";

    /// <summary>Only an issued invoice can be cancelled through this operation.</summary>
    public const string NotIssued = "INVOICE_NOT_ISSUED";

    /// <summary>The invoice already has payments recorded against it.</summary>
    public const string HasPayments = "INVOICE_HAS_PAYMENTS";

    /// <summary>The requested credit exceeds the invoice's remaining balance.</summary>
    public const string CreditExceedsRemainingBalance = "INVOICE_CREDIT_EXCEEDS_REMAINING_BALANCE";

    /// <summary>The invoice state does not allow issuing a credit.</summary>
    public const string NotCreditable = "INVOICE_NOT_CREDITABLE";
}
