using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.Expenses;

/// <summary>
/// Request body for rejecting an expense (endpoint E145).
/// </summary>
public sealed class RejectExpenseDto
{
    /// <summary>Mandatory reason the expense was rejected.</summary>
    [Required]
    [MaxLength(2000)]
    public string Reason { get; init; } = string.Empty;

    /// <summary>Optimistic-concurrency token from the last read.</summary>
    [Required]
    public string Version { get; init; } = string.Empty;
}
