namespace ERP.Application.Common.Errors;

public static class JournalEntryErrors
{
    public const string NotFound = "JOURNAL_ENTRY_NOT_FOUND";
    public const string LineNotFound = "JOURNAL_LINE_NOT_FOUND";
    public const string AccountNotFound = "JOURNAL_ACCOUNT_NOT_FOUND";

    public const string NotDraft = "JOURNAL_ENTRY_NOT_DRAFT";
    public const string SystemGenerated = "JOURNAL_ENTRY_SYSTEM_GENERATED";
    public const string InvalidVersion = "JOURNAL_ENTRY_INVALID_VERSION";
    public const string VersionConflict = "JOURNAL_ENTRY_VERSION_CONFLICT";

    public const string FieldNotAllowed = "JOURNAL_FIELD_NOT_ALLOWED";
    public const string EntryDateRequired = "JOURNAL_ENTRY_DATE_REQUIRED";
    public const string TooFewLines = "JOURNAL_TOO_FEW_LINES";
    public const string InvalidLine = "JOURNAL_INVALID_LINE";
    public const string AccountInactive = "JOURNAL_ACCOUNT_INACTIVE";
    public const string Unbalanced = "JOURNAL_UNBALANCED";

    public const string InvalidPaging = "JOURNAL_INVALID_PAGING";
    public const string InvalidSort = "JOURNAL_INVALID_SORT";
    public const string InvalidStatus = "JOURNAL_INVALID_STATUS";
    public const string InvalidSourceType = "JOURNAL_INVALID_SOURCE_TYPE";
    public const string InvalidPeriod = "JOURNAL_INVALID_PERIOD";

    // Posting (E158) and reversal (E159)
    public const string NotEnoughLines = "JOURNAL_NOT_ENOUGH_LINES";
    public const string AlreadyPosted = "JOURNAL_ENTRY_ALREADY_POSTED";
    public const string NotPosted = "JOURNAL_ENTRY_NOT_POSTED";
    public const string AlreadyReversed = "JOURNAL_ENTRY_ALREADY_REVERSED";
    public const string CannotReverseReversal = "JOURNAL_CANNOT_REVERSE_A_REVERSAL";
    public const string ReasonRequired = "JOURNAL_REVERSAL_REASON_REQUIRED";

    /// <summary>A code followed by a readable message, for example when the message must state the difference.</summary>
    public static string With(string code, string message) => $"{code}: {message}";

    /// <summary>The code part of an error made with <see cref="With"/> (or the error itself when it has no message).</summary>
    public static string CodeOf(string? error)
    {
        if (string.IsNullOrEmpty(error))
            return string.Empty;

        var separator = error.IndexOf(':');
        return separator < 0 ? error : error[..separator];
    }
}
