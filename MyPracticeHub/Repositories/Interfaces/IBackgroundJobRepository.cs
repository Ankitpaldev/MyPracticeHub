using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Jobs;
using MyPracticeHub.Models.Entities;

namespace MyPracticeHub.Repositories.Interfaces;

/// <summary>
/// Persistence and concurrency-safe state-transition contract for background jobs.
/// </summary>
public interface IBackgroundJobRepository
{
    Task<BackgroundJob?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<BackgroundJob?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new job or returns the existing job if a matching IdempotencyKey already exists,
    /// handling concurrent duplicate insert races safely.
    /// </summary>
    Task<(BackgroundJob Job, bool Created)> CreateOrGetByIdempotencyKeyAsync(
        BackgroundJob job,
        CancellationToken cancellationToken = default);

    Task<PagedResult<BackgroundJob>> GetPagedAsync(
        JobFilterQueryDto filter,
        CancellationToken cancellationToken = default);

    Task<JobSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Fetches IDs of jobs that are ready to execute (pending with no future NextRetryAt)
    /// or abandoned in Processing with an expired lease (crash recovery), ordered by Priority DESC, CreatedAt ASC.
    /// </summary>
    Task<IReadOnlyList<int>> GetDueJobIdsAsync(
        int maxCount,
        DateTime utcNow,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically claims a ready or lease-expired job for the specified worker instance.
    /// Returns the claimed job snapshot or null if already claimed/cancelled/not due.
    /// </summary>
    Task<BackgroundJob?> TryClaimJobAsync(
        int jobId,
        string workerId,
        TimeSpan leaseDuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Renews the processing lease for an active job.
    /// Returns false if the lease was lost or cancellation was requested in the database.
    /// </summary>
    Task<bool> RenewLeaseAsync(
        int jobId,
        string workerId,
        TimeSpan leaseDuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a leased Processing job as Completed.
    /// </summary>
    Task<bool> MarkCompletedAsync(
        int jobId,
        string workerId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Handles execution failure: either schedules an exponential-backoff retry (Pending + NextRetryAt)
    /// or transitions to terminal Failed when retries are exhausted.
    /// </summary>
    Task<bool> MarkFailedOrScheduleRetryAsync(
        int jobId,
        string workerId,
        string errorMessage,
        DateTime? nextRetryAt,
        int updatedRetryCount,
        bool isTerminalFailure,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a leased Processing job as Cancelled after cooperative cancellation.
    /// </summary>
    Task<bool> MarkCancelledAsync(
        int jobId,
        string workerId,
        string? reason,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Releases a leased Processing job back to Pending when the worker host shuts down gracefully.
    /// </summary>
    Task<bool> ReleaseLeaseForShutdownAsync(
        int jobId,
        string workerId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Requests cancellation of a Pending or Processing job.
    /// Pending jobs transition immediately to Cancelled; Processing jobs set CancellationRequested = true.
    /// </summary>
    Task<BackgroundJob> RequestCancelAsync(
        int id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Resets a Failed job back to Pending for manual retry.
    /// </summary>
    Task<BackgroundJob> RetryJobAsync(
        int id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Transitions any Pending jobs with CancellationRequested=true to Cancelled during recovery sweeps.
    /// </summary>
    Task<int> FinalizePendingCancellationsAsync(CancellationToken cancellationToken = default);
}
