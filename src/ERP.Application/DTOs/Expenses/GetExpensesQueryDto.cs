namespace ERP.Application.DTOs.Expenses;

/// <summary>
/// Query parameters accepted by <c>GET /api/v1/expenses</c> (endpoint E140).
/// </summary>
public sealed class GetExpensesQueryDto
{
    /// <summary>Maximum allowed page size.</summary>
    public const int MaximumPageSize = 100;

    /// <summary>Filter by category identifier.</summary>
    public Guid? CategoryId { get; set; }

    /// <summary>Filter by lifecycle state (Draft, Submitted, Approved, Rejected, Paid).</summary>
    public string? Status { get; set; }

    /// <summary>Filter by contract link.</summary>
    public Guid? ContractId { get; set; }

    /// <summary>Filter by assignment link.</summary>
    public Guid? AssignmentId { get; set; }

    /// <summary>Filter by employee link.</summary>
    public Guid? EmployeeId { get; set; }

    /// <summary>Inclusive lower bound on the expense date.</summary>
    public DateOnly? From { get; set; }

    /// <summary>Inclusive upper bound on the expense date.</summary>
    public DateOnly? To { get; set; }

    /// <summary>Inclusive lower bound on the recorded amount.</summary>
    public decimal? MinAmount { get; set; }

    /// <summary>Inclusive upper bound on the recorded amount.</summary>
    public decimal? MaxAmount { get; set; }

    /// <summary>Text match over the description.</summary>
    public string? Search { get; set; }

    /// <summary>Sort field. Supported values: <c>expenseDate</c>, <c>amount</c>, <c>createdAt</c>. Defaults to newest first.</summary>
    public string SortBy { get; set; } = "expenseDate";

    /// <summary>When true, results are returned in descending order. Defaults to true.</summary>
    public bool Descending { get; set; } = true;

    /// <summary>One-based page number. Defaults to 1.</summary>
    public int PageNumber { get; set; } = 1;

    /// <summary>Items per page. Defaults to 10 and must not exceed <see cref="MaximumPageSize"/>.</summary>
    public int PageSize { get; set; } = 10;
}
