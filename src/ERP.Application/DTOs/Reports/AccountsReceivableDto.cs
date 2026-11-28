namespace ERP.Application.DTOs.Reports;

public sealed class AccountsReceivableDto
{
    public DateOnly AsOfDate { get; init; }

    /// <summary>Remaining balance of all open invoices (not only the current page).</summary>
    public decimal TotalOutstanding { get; init; }

    /// <summary>The part of the outstanding balance whose due date is before the as-of date.</summary>
    public decimal TotalOverdue { get; init; }

    /// <summary>Always five buckets: Current, 1-30, 31-60, 61-90 and 90+ days overdue (default boundaries, DR-19).</summary>
    public IReadOnlyList<AgingBucketDto> AgingBuckets { get; init; } = [];

    public IReadOnlyList<ReceivableInvoiceDto> Invoices { get; init; } = [];

    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages { get; init; }

    /// <summary>Balance of the receivable account (1200) in the ledger. Null when a client filter is used.</summary>
    public decimal? ReceivableLedgerBalance { get; init; }

    /// <summary>TotalOutstanding minus the ledger balance. Zero means the report reconciles with the ledger.</summary>
    public decimal? ReconciliationDifference { get; init; }

    public bool? IsReconciled { get; init; }

    public ReportMetaDto Meta { get; init; } = new();
}

public sealed class AgingBucketDto
{
    public string Bucket { get; init; } = string.Empty;
    public decimal Amount { get; init; }
}

public sealed class ReceivableInvoiceDto
{
    public Guid InvoiceId { get; init; }
    public string InvoiceNumber { get; init; } = string.Empty;
    public Guid ClientId { get; init; }
    public string ClientName { get; init; } = string.Empty;
    public DateOnly IssueDate { get; init; }
    public DateOnly DueDate { get; init; }
    public decimal TotalAmount { get; init; }
    public decimal PaidAmount { get; init; }
    public decimal RemainingBalance { get; init; }

    /// <summary>Days past the due date at the as-of date; 0 when not yet due.</summary>
    public int DaysOverdue { get; init; }
}
