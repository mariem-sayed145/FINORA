using System.Text.Json;
using ERP.Domain.Enums;

namespace ERP.Application.Services.Implementations.AI;

/// <summary>What a request asked for. It is kept as JSON in AIRequest.InputSummary (scope summary, no raw financial data).</summary>
public sealed record AiJobParameters(
    DateOnly? From = null,
    DateOnly? To = null,
    string? AnalysisType = null,
    string? Question = null,
    Guid? CategoryId = null,
    Guid? ContractId = null,
    int? HorizonDays = null,
    string? ReportType = null)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public static AiJobParameters? FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            return JsonSerializer.Deserialize<AiJobParameters>(json, Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

/// <summary>Maps the stored request status to the API job status (spec section 28).</summary>
public static class AiJobStatusMapper
{
    public static string ToApi(AIRequestStatus status) => status switch
    {
        AIRequestStatus.Pending => "Queued",
        AIRequestStatus.Processing => "Running",
        AIRequestStatus.Completed => "Succeeded",
        _ => "Failed"
    };

    public static bool TryParse(string? value, out AIRequestStatus status)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "queued": status = AIRequestStatus.Pending; return true;
            case "running": status = AIRequestStatus.Processing; return true;
            case "succeeded": status = AIRequestStatus.Completed; return true;
            case "failed": status = AIRequestStatus.Failed; return true;
            default: status = default; return false;
        }
    }
}
