namespace ERP.Application.DTOs.Billing;

/// <summary>
/// Query parameters accepted by <c>GET /api/v1/invoices</c> (endpoint E116).
/// </summary>
public sealed class GetInvoicesQueryDto
{
    /// <summary>Maximum allowed page size.</summary>
    public const int MaximumPageSize = 100;

    /// <summary>Filter by lifecycle state.</summary>
    public string? Status { get; set; }

    /// <summary>Filter by client.</summary>
    public Guid? ClientId { get; set; }

    /// <summary>Filter by originating contract.</summary>
    public Guid? ContractId { get; set; }

    /// <summary>Filter by billed assignment.</summary>
    public Guid? AssignmentId { get; set; }

    /// <summary>Inclusive lower bound on the issue date.</summary>
    public DateOnly? IssueFrom { get; set; }

    /// <summary>Inclusive upper bound on the issue date.</summary>
    public DateOnly? IssueTo { get; set; }

    /// <summary>Inclusive lower bound on the due date.</summary>
    public DateOnly? DueFrom { get; set; }

    /// <summary>Inclusive upper bound on the due date.</summary>
    public DateOnly? DueTo { get; set; }

    /// <summary>When true, only invoices past their due date with a remaining balance are returned.</summary>
    public bool? Overdue { get; set; }

    /// <summary>Inclusive lower bound on the invoice total.</summary>
    public decimal? MinTotal { get; set; }

    /// <summary>Inclusive upper bound on the invoice total.</summary>
    public decimal? MaxTotal { get; set; }

    /// <summary>Text match over the invoice number.</summary>
    public string? Search { get; set; }

    /// <summary>
    /// Sort field. Supported values: <c>invoiceNumber</c>, <c>issueDate</c>,
    /// <c>dueDate</c>, <c>total</c>, <c>createdAt</c>. Defaults to newest first.
    /// </summary>
    public string SortBy { get; set; } = "createdAt";

    /// <summary>When true, results are returned in descending order. Defaults to true.</summary>
    public bool Descending { get; set; } = true;

    /// <summary>One-based page number. Defaults to 1.</summary>
    public int PageNumber { get; set; } = 1;

    /// <summary>Items per page. Defaults to 10 and must not exceed <see cref="MaximumPageSize"/>.</summary>
    public int PageSize { get; set; } = 10;
}
