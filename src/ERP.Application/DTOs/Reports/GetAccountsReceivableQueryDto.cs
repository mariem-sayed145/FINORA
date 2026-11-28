namespace ERP.Application.DTOs.Reports;

public sealed class GetAccountsReceivableQueryDto
{
    /// <summary>Balance date. Defaults to today.</summary>
    public DateOnly? AsOfDate { get; init; }

    public Guid? ClientId { get; init; }

    /// <summary>1-based page number. Defaults to 1.</summary>
    public int? Page { get; init; }

    /// <summary>Rows per page, 1 to 100. Defaults to 20.</summary>
    public int? PageSize { get; init; }

    /// <summary>dueDate (default, oldest first), remainingBalance or daysOverdue (biggest first).</summary>
    public string? SortBy { get; init; }
}
