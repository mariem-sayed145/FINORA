namespace ERP.Application.DTOs.Accounting;

public sealed class ReconciliationDto
{
    public DateOnly AsOfDate { get; init; }

    /// <summary>What the open invoices say is still owed.</summary>
    public decimal InvoiceOpenBalanceTotal { get; init; }

    /// <summary>What the receivable account (1200) says is still owed.</summary>
    public decimal ReceivableLedgerBalance { get; init; }

    /// <summary>InvoiceOpenBalanceTotal - ReceivableLedgerBalance.</summary>
    public decimal Difference { get; init; }

    public bool IsReconciled { get; init; }
}
