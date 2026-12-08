using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace ERP.Application.DTOs.Reports;

/// <summary>Parameters for submitting a supported report for background generation.</summary>
public sealed class GenerateReportRequestDto
{
    /// <summary>Supported report to generate asynchronously.</summary>
    [Required]
    [RegularExpression("^(Revenue|Expenses|ProfitAndLoss|AccountsReceivable|CashFlow|TrialBalance)$")]
    public string ReportType { get; init; } = string.Empty;

    /// <summary>Object-valued query parameters for the selected report.</summary>
    [Required]
    public JsonElement Parameters { get; init; }
}
