using System.ComponentModel.DataAnnotations;

namespace ERP.Application.DTOs.AI;

/// <summary>Request for an estimated future cash-flow series.</summary>
public sealed class CashFlowForecastRequestDto
{
    /// <summary>Number of future days to forecast; defaults to 60.</summary>
    [Range(1, 365)]
    public int HorizonDays { get; init; } = 60;
}
