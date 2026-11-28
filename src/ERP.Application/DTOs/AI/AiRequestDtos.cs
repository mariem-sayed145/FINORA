namespace ERP.Application.DTOs.AI;

public sealed class AiPeriodRequestDto
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
}

/// <summary>E195 request.</summary>
public sealed class AiFinancialAnalysisRequestDto
{
    /// <summary>TrendsAndRisks, Profitability or CashPosition. The catalog is TBD in the spec; empty means TrendsAndRisks.</summary>
    public string? AnalysisType { get; init; }

    /// <summary>Optional free text. It is untrusted and is cleaned and limited before use.</summary>
    public string? Question { get; init; }

    public AiPeriodRequestDto? Period { get; init; }
}

/// <summary>E196 request.</summary>
public sealed class AiAnomalyDetectionRequestDto
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public Guid? CategoryId { get; init; }
    public Guid? ContractId { get; init; }
}

/// <summary>E197 request.</summary>
public sealed class AiCashFlowForecastRequestDto
{
    /// <summary>30, 60 or 90.</summary>
    public int? HorizonDays { get; init; }
}

/// <summary>E198 request.</summary>
public sealed class AiReportSummaryRequestDto
{
    /// <summary>ProfitAndLoss, Expenses, CashFlow or FinancialKpis.</summary>
    public string? ReportType { get; init; }

    public AiPeriodRequestDto? Parameters { get; init; }

    /// <summary>Summarizing a previously generated report is not supported yet (422).</summary>
    public Guid? ReportJobId { get; init; }
}

/// <summary>202 response of E195-E198.</summary>
public sealed class AiJobAcceptedDto
{
    public Guid JobId { get; init; }
    public string Type { get; init; } = string.Empty;
    public string Status { get; init; } = "Queued";
    public string StatusUrl { get; init; } = string.Empty;
}

/// <summary>E199/E200.</summary>
public sealed class AiJobDto
{
    public Guid JobId { get; init; }
    public string Type { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
    public string? ErrorSummary { get; init; }
    public string? ResultUrl { get; init; }
}

public sealed class GetAiJobsQueryDto
{
    public string? Type { get; init; }
    public string? Status { get; init; }
    public DateTime? CreatedFrom { get; init; }
    public DateTime? CreatedTo { get; init; }
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed class AiJobListDto
{
    public IReadOnlyList<AiJobDto> Items { get; init; } = [];
    public int PageNumber { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages { get; init; }
}
