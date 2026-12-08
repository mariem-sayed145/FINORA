using System.Text.Json;

namespace ERP.Application.DTOs.AI;

/// <summary>Serialized result returned for a completed AI background job.</summary>
public sealed class AiResultDto
{
    /// <summary>Identifier of the completed AI job.</summary>
    public Guid JobId { get; init; }

    /// <summary>AI capability that produced the result.</summary>
    public string Type { get; init; } = string.Empty;

    /// <summary>Capability-specific result containing trusted facts and advisory commentary.</summary>
    public JsonElement Result { get; init; }

    /// <summary>UTC completion time, when available.</summary>
    public DateTime? CompletedAt { get; init; }
}
