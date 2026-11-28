namespace ERP.Application.Services.Implementations.AI;

/// <summary>One figure calculated by the backend, with where it came from.</summary>
public sealed record AiFact(string Label, decimal Value, string SourceType, string? SourceReference = null);

/// <summary>
/// Everything the model may use. It is built by the backend from data the requester may read, so the model never
/// reads anything else (SRS-AI-002, SRS-AI-007).
/// </summary>
public sealed record AiContext(
    string Type,
    IReadOnlyList<AiFact> Facts,
    DateOnly? PeriodFrom = null,
    DateOnly? PeriodTo = null,
    string? Question = null,
    IReadOnlyList<string>? Limitations = null);
