namespace ERP.Application.Services.Implementations.AI;

/// <summary>What to do when the number check finds a number that is not in the facts. The choice is still TBD (SRS-AI-004).</summary>
public enum AiValidationMode
{
    /// <summary>Return the result and list the numbers (default).</summary>
    Flag,

    /// <summary>Fail the job.</summary>
    Reject
}

public sealed class AiExecutionOptions
{
    /// <summary>Extra attempts after the first one, for transient failures only.</summary>
    public int MaxRetries { get; init; } = 2;

    /// <summary>Wait before the first retry. It doubles each time.</summary>
    public TimeSpan BaseDelay { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>The longest one provider call may take.</summary>
    public TimeSpan CallTimeout { get; init; } = TimeSpan.FromSeconds(30);

    public AiValidationMode ValidationMode { get; init; } = AiValidationMode.Flag;

    /// <summary>How the executor waits between attempts. Tests replace it so they do not really wait.</summary>
    public Func<TimeSpan, CancellationToken, Task> Delay { get; init; } = Task.Delay;
}
