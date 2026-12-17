namespace MyPracticeHub.Services.BackgroundJobs.Abstractions;

/// <summary>
/// Execution metadata passed to a background job handler.
/// </summary>
public sealed class BackgroundJobContext
{
    public int JobId { get; init; }
    public string JobType { get; init; } = string.Empty;
    public string RawPayload { get; init; } = "{}";
    public string CorrelationId { get; init; } = string.Empty;
    public string? IdempotencyKey { get; init; }
    public int RetryCount { get; init; }
    public int MaxRetries { get; init; }
    public string WorkerId { get; init; } = string.Empty;
    public string? CreatedByUserId { get; init; }
}
