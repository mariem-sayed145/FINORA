using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Organization;

/// <summary>Filters, sorts, and pages an employee's open tasks.</summary>
public sealed class GetEmployeeOpenTasksQueryDto
{
    public const int MaximumPageSize = 100;

    /// <summary>One-based page number.</summary>
    [Range(1, int.MaxValue)]
    public int PageNumber { get; init; } = 1;

    /// <summary>Number of results per page, up to 100.</summary>
    [Range(1, MaximumPageSize)]
    public int PageSize { get; init; } = 20;

    /// <summary>Supported sort fields: <c>deadline</c> or <c>priority</c>.</summary>
    public string SortBy { get; init; } = "deadline";

    /// <summary>Sorts in descending order when true.</summary>
    public bool Descending { get; init; }
}
