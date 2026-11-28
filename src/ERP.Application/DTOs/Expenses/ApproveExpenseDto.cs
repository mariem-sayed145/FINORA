using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Expenses;

/// <summary>
/// Request body for approving an expense (endpoint E144).
/// </summary>
public sealed class ApproveExpenseDto
{
    /// <summary>Optimistic-concurrency token from the last read.</summary>
    [Required]
    public string Version { get; init; } = string.Empty;
}
