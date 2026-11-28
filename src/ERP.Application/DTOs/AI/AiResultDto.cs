namespace ERP.Application.DTOs.AI;

/// <summary>
/// The result of an AI job (spec section 29). Calculated facts come from the backend; the commentary comes from
/// the model and is kept apart from them (SRS-AI-003).
/// </summary>
public sealed class AiResultDto
{
    public Guid JobId { get; init; }
    public string Type { get; init; } = string.Empty;
    public IReadOnlyList<AiFactDto> CalculatedFacts { get; init; } = [];
    public AiCommentaryDto AiCommentary { get; init; } = new();
    public IReadOnlyList<string> Limitations { get; init; } = [];
    public AiValidationDto Validation { get; init; } = new();
    public DateTime GeneratedAt { get; init; }
}

public sealed class AiFactDto
{
    public string Label { get; init; } = string.Empty;
    public decimal Value { get; init; }
    public AiPeriodDto? Period { get; init; }
    public AiFactSourceDto Source { get; init; } = new();
}

public sealed class AiPeriodDto
{
    public DateOnly From { get; init; }
    public DateOnly To { get; init; }
}

public sealed class AiFactSourceDto
{
    public string Type { get; init; } = string.Empty;
    public string? Reference { get; init; }
}

public sealed class AiCommentaryDto
{
    public string Summary { get; init; } = string.Empty;
    public IReadOnlyList<string> Recommendations { get; init; } = [];
}

/// <summary>Whether every number in the commentary was found in the facts (SRS-AI-004).</summary>
public sealed class AiValidationDto
{
    /// <summary>Passed, Flagged or Rejected.</summary>
    public string Status { get; init; } = "Passed";

    public IReadOnlyList<AiFlaggedItemDto> FlaggedItems { get; init; } = [];
}

public sealed class AiFlaggedItemDto
{
    public string Text { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
}
