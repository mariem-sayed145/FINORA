namespace ERP.Application.DTOs.Billing;

/// <summary>
/// Query parameters accepted by <c>GET /api/v1/payments</c> (endpoint E132) and
/// reused by the per-invoice list (E131).
/// </summary>
public sealed class GetPaymentsQueryDto
{
    /// <summary>Maximum allowed page size.</summary>
    public const int MaximumPageSize = 100;

    /// <summary>Filter by invoice. Ignored by the per-invoice endpoint, which supplies its own.</summary>
    public Guid? InvoiceId { get; set; }

    /// <summary>Filter by payment status.</summary>
    public string? Status { get; set; }

    /// <summary>Filter by payment method.</summary>
    public string? Method { get; set; }

    /// <summary>Inclusive lower bound on the payment date.</summary>
    public DateOnly? From { get; set; }

    /// <summary>Inclusive upper bound on the payment date.</summary>
    public DateOnly? To { get; set; }

    /// <summary>Inclusive lower bound on the amount.</summary>
    public decimal? MinAmount { get; set; }

    /// <summary>Inclusive upper bound on the amount.</summary>
    public decimal? MaxAmount { get; set; }

    /// <summary>Text match over the bank reference.</summary>
    public string? Search { get; set; }

    /// <summary>Sort field. Supported values: <c>paymentDate</c>, <c>recordedAt</c>, <c>amount</c>.</summary>
    public string SortBy { get; set; } = "paymentDate";

    /// <summary>When true, results are returned in descending order. Defaults to newest first.</summary>
    public bool Descending { get; set; } = true;

    /// <summary>One-based page number. Defaults to 1.</summary>
    public int PageNumber { get; set; } = 1;

    /// <summary>Items per page. Defaults to 10 and must not exceed <see cref="MaximumPageSize"/>.</summary>
    public int PageSize { get; set; } = 10;
}
