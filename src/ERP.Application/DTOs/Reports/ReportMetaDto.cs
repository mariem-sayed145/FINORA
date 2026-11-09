namespace ERP.Application.DTOs.Reports;

/// <summary>Metadata carried by every report response (API spec section 23).</summary>
public sealed class ReportMetaDto
{
    public string Report { get; init; } = string.Empty;

    public IReadOnlyDictionary<string, object?> Parameters { get; init; } = new Dictionary<string, object?>();

    public DateTime GeneratedAt { get; init; }

    public string DataSource { get; init; } = "PostedLedger";
}

/// <summary>One row of a grouped report (a client, a month, a category...).</summary>
public sealed class ReportBreakdownItemDto
{
    public string Key { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public decimal Amount { get; init; }
}
