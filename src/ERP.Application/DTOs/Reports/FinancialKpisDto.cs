namespace ERP.Application.DTOs.Reports;

public sealed class FinancialKpisDto
{
    public decimal TotalRevenue { get; init; }
    public decimal TotalExpenses { get; init; }
    public decimal NetProfit { get; init; }

    /// <summary>Remaining balance of all open invoices today (same value as the dashboards).</summary>
    public decimal OutstandingReceivables { get; init; }

    public decimal OverdueAmount { get; init; }

    /// <summary>Payments received in the period / invoices issued in the period, as a percentage. Null when nothing was invoiced.</summary>
    public decimal? CollectionRate { get; init; }

    public decimal CashPosition { get; init; }

    /// <summary>Names of values returned as null because they cannot be calculated.</summary>
    public IReadOnlyList<string> Unavailable { get; init; } = [];

    public ReportMetaDto Meta { get; init; } = new();
}
