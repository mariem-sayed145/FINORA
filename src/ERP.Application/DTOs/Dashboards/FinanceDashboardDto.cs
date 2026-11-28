namespace ERP.Application.DTOs.Dashboards;

public sealed class FinanceDashboardDto
{
    public DashboardPeriodDto Period { get; init; } = new();

    /// <summary>Number of invoices issued in the period per status. Every status is always present, with 0 when empty.</summary>
    public IReadOnlyDictionary<string, int> InvoicesByStatus { get; init; } = new Dictionary<string, int>();

    /// <summary>Open invoices past their due date, oldest first (at most 10).</summary>
    public IReadOnlyList<OverdueInvoiceDto> OverdueInvoices { get; init; } = [];

    /// <summary>Latest completed payments received in the period (at most 10).</summary>
    public IReadOnlyList<RecentPaymentDto> RecentPayments { get; init; } = [];

    /// <summary>Remaining balance of all open invoices today (not limited to the period).</summary>
    public decimal OutstandingBalances { get; init; }

    public decimal OverdueAmount { get; init; }

    public ExpensesSummaryDto ExpensesSummary { get; init; } = new();

    public TrialBalanceStatusDto TrialBalanceStatus { get; init; } = new();

    /// <summary>Always empty for now: AI results are not persisted yet (SRS-AI-010 is TBD).</summary>
    public IReadOnlyList<FlaggedAnomalyDto> FlaggedAnomalies { get; init; } = [];

    public DateTime DataAsOf { get; init; }
}

public sealed class OverdueInvoiceDto
{
    public Guid InvoiceId { get; init; }

    public string InvoiceNumber { get; init; } = string.Empty;

    public string ClientName { get; init; } = string.Empty;

    public DateOnly DueDate { get; init; }

    public decimal RemainingBalance { get; init; }

    public int DaysOverdue { get; init; }
}

public sealed class RecentPaymentDto
{
    public Guid PaymentId { get; init; }

    public Guid InvoiceId { get; init; }

    public string InvoiceNumber { get; init; } = string.Empty;

    public decimal Amount { get; init; }

    public DateTime PaymentDate { get; init; }

    public string Method { get; init; } = string.Empty;

    public string Reference { get; init; } = string.Empty;
}

public sealed class ExpensesSummaryDto
{
    /// <summary>Expense total from the posted ledger. Matches the Management dashboard (AC-17).</summary>
    public decimal TotalExpenses { get; init; }

    /// <summary>Number of expense records (Submitted, Approved or Paid) dated in the period.</summary>
    public int RecordedCount { get; init; }

    public decimal RecordedAmount { get; init; }

    /// <summary>Biggest categories by recorded amount (at most 5).</summary>
    public IReadOnlyList<ExpenseCategorySummaryDto> TopCategories { get; init; } = [];
}

public sealed class ExpenseCategorySummaryDto
{
    public Guid CategoryId { get; init; }

    public string Name { get; init; } = string.Empty;

    public decimal Amount { get; init; }
}

public sealed class TrialBalanceStatusDto
{
    public bool IsBalanced { get; init; }

    public DateOnly AsOfDate { get; init; }
}

public sealed class FlaggedAnomalyDto
{
    public Guid ExpenseId { get; init; }

    public string Reason { get; init; } = string.Empty;
}
