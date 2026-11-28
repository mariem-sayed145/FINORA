namespace ERP.Application.Common.Errors;

/// <summary>
/// Stable error codes returned by the payment endpoints
/// (SRS-FR-042..045, SRS-PAY-001..009, BRP-06).
/// </summary>
public static class PaymentErrors
{
    public const string NotFound = "PAYMENT_NOT_FOUND";

    /// <summary>The invoice the payment belongs to does not exist.</summary>
    public const string InvoiceNotFound = "PAYMENT_INVOICE_NOT_FOUND";

    /// <summary>The amount is zero or negative.</summary>
    public const string InvalidAmount = "PAYMENT_INVALID_AMOUNT";

    /// <summary>The payment exceeds the invoice's remaining balance (BRP-06).</summary>
    public const string ExceedsRemainingBalance = "PAYMENT_EXCEEDS_REMAINING_BALANCE";

    /// <summary>The invoice state does not accept payments (draft, cancelled or fully paid).</summary>
    public const string InvoiceNotPayable = "PAYMENT_INVOICE_NOT_PAYABLE";

    /// <summary>The payment date is in the future.</summary>
    public const string FutureDate = "PAYMENT_FUTURE_DATE";

    /// <summary>The payment has already been reversed.</summary>
    public const string AlreadyReversed = "PAYMENT_ALREADY_REVERSED";

    /// <summary>A reversal reason is required.</summary>
    public const string ReasonRequired = "PAYMENT_REASON_REQUIRED";

    /// <summary>The supplied version token could not be decoded.</summary>
    public const string InvalidVersion = "PAYMENT_INVALID_VERSION";

    /// <summary>The record was modified by someone else since it was read.</summary>
    public const string VersionConflict = "PAYMENT_VERSION_CONFLICT";
}
