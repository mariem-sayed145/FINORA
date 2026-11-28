namespace ERP.Application.Common.Errors;

/// <summary>Errors of the ledger, account balances and reconciliation endpoints (E165, E166, E167, E169).</summary>
public static class LedgerErrors
{
    public const string AccountNotFound = "LEDGER_ACCOUNT_NOT_FOUND";
    public const string PeriodRequired = "LEDGER_PERIOD_REQUIRED";
    public const string InvalidPeriod = "LEDGER_INVALID_PERIOD";
    public const string InvalidPaging = "LEDGER_INVALID_PAGING";
    public const string InvalidSort = "LEDGER_INVALID_SORT";
    public const string InvalidSourceType = "LEDGER_INVALID_SOURCE_TYPE";
    public const string InvalidAccountType = "LEDGER_INVALID_ACCOUNT_TYPE";

    /// <summary>The receivable account (1200) is missing or inactive, so the reconciliation cannot be made (422).</summary>
    public const string ReceivableMappingNotConfigured = "ACCOUNTING_RECEIVABLE_MAPPING_NOT_CONFIGURED";
}
