using MyPracticeHub.Models.Enums;

namespace MyPracticeHub.Models.Entities;

/// <summary>
/// Persistent background job entity supporting multi-instance leasing,
/// exponential backoff retries, cooperative cancellation, and idempotency.
/// </summary>
public class BackgroundJob
{
    public int Id { get; set; }
    public string JobType { get; set; } = string.Empty;
    public string Payload { get; set; } = "{}";
    public JobStatus Status { get; set; } = JobStatus.Pending;
    public int Priority { get; set; }
    public int RetryCount { get; set; }
    public int MaxRetries { get; set; } = 3;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? NextRetryAt { get; set; }
    public string? LastError { get; set; }
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>
    /// Optional client-supplied idempotency key preventing duplicate job creation on retries.
    /// </summary>
    public string? IdempotencyKey { get; set; }

    /// <summary>
    /// Worker instance identifier currently holding the execution lease.
    /// </summary>
    public string? LockedBy { get; set; }

    /// <summary>
    /// UTC timestamp when the active processing lease expires, allowing crash recovery.
    /// </summary>
    public DateTime? LockedUntil { get; set; }

    /// <summary>
    /// Persisted cancellation flag enabling cross-instance cooperative cancellation.
    /// </summary>
    public bool CancellationRequested { get; set; }

    /// <summary>
    /// Optional identity of the user who submitted the job.
    /// </summary>
    public string? CreatedByUserId { get; set; }

    /// <summary>
    /// SQL Server optimistic concurrency token.
    /// </summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
