namespace ERP.Application.Common.Errors;

public static class AccountErrors
{
    public const string NotFound = "ACCOUNT_NOT_FOUND";
    public const string ParentNotFound = "ACCOUNT_PARENT_NOT_FOUND";
    public const string DuplicateCode = "ACCOUNT_DUPLICATE_CODE";
    public const string InvalidType = "ACCOUNT_INVALID_TYPE";
    public const string InvalidVersion = "ACCOUNT_INVALID_VERSION";
    public const string VersionConflict = "ACCOUNT_VERSION_CONFLICT";
    public const string InUse = "ACCOUNT_IN_USE";
    public const string HasPostedLines = "ACCOUNT_HAS_POSTED_LINES";
    public const string ParentCycle = "ACCOUNT_PARENT_CYCLE";
    public const string InvalidPaging = "ACCOUNT_INVALID_PAGING";
    public const string InvalidSort = "ACCOUNT_INVALID_SORT";
}
