namespace MyPracticeHub.Helpers;

/// <summary>
/// Strongly-typed configuration options bound from the "BackgroundJobs" section in appsettings.json.
/// </summary>
public sealed class BackgroundJobOptions
{
    public const string SectionName = "BackgroundJobs";

    /// <summary>
    /// Maximum number of jobs executed concurrently by this worker instance.
    /// </summary>
    public int MaxConcurrency { get; set; } = 4;

    /// <summary>
    /// Bounded capacity of the in-memory notification channel.
    /// </summary>
    public int ChannelCapacity { get; set; } = 1000;

    /// <summary>
    /// Interval in seconds between recovery and retry-sweep database polls.
    /// </summary>
    public int PollingIntervalSeconds { get; set; } = 5;

    /// <summary>
    /// Duration in seconds for which a worker holds a processing lease on a job.
    /// </summary>
    public int LeaseDurationSeconds { get; set; } = 60;

    /// <summary>
    /// Interval in seconds between lease heartbeats and cross-instance cancellation checks.
    /// </summary>
    public int LeaseRenewalIntervalSeconds { get; set; } = 15;

    /// <summary>
    /// Base delay in seconds for exponential backoff retries (base * 2^attempt).
    /// </summary>
    public int BaseRetryDelaySeconds { get; set; } = 2;

    /// <summary>
    /// Maximum cap in seconds for exponential backoff delays.
    /// </summary>
    public int MaxRetryDelaySeconds { get; set; } = 300;

    /// <summary>
    /// Maximum time in seconds to wait for active jobs during graceful shutdown.
    /// </summary>
    public int ShutdownTimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Default maximum retry attempts when a job submission does not specify MaxRetries.
    /// </summary>
    public int DefaultMaxRetries { get; set; } = 3;
}
