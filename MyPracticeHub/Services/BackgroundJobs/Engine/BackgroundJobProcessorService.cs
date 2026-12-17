using Microsoft.Extensions.Options;
using MyPracticeHub.Helpers;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Repositories.Interfaces;
using MyPracticeHub.Services.BackgroundJobs.Abstractions;
using Serilog.Context;

namespace MyPracticeHub.Services.BackgroundJobs.Engine;

/// <summary>
/// Long-running BackgroundService that consumes job notifications from a bounded Channel,
/// enforces configurable concurrency, maintains processing leases, recovers interrupted jobs,
/// schedules exponential-backoff retries, and supports graceful shutdown.
/// </summary>
public sealed class BackgroundJobProcessorService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IBackgroundJobQueue _queue;
    private readonly IBackgroundJobHandlerRegistry _handlerRegistry;
    private readonly IBackgroundJobCancellationRegistry _cancellationRegistry;
    private readonly BackgroundJobOptions _options;
    private readonly ILogger<BackgroundJobProcessorService> _logger;
    private readonly string _workerInstanceId;

    public BackgroundJobProcessorService(
        IServiceScopeFactory scopeFactory,
        IBackgroundJobQueue queue,
        IBackgroundJobHandlerRegistry handlerRegistry,
        IBackgroundJobCancellationRegistry cancellationRegistry,
        IOptions<BackgroundJobOptions> options,
        ILogger<BackgroundJobProcessorService> logger)
    {
        _scopeFactory = scopeFactory;
        _queue = queue;
        _handlerRegistry = handlerRegistry;
        _cancellationRegistry = cancellationRegistry;
        _options = options.Value;
        _logger = logger;

        var rawId = $"{Environment.MachineName}-{Environment.ProcessId}-{Guid.NewGuid():N}";
        _workerInstanceId = rawId.Length <= 128 ? rawId : rawId[..128];
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var maxConcurrency = Math.Max(1, _options.MaxConcurrency);
        _logger.LogInformation(
            "BackgroundJobProcessorService starting (WorkerInstanceId: {WorkerInstanceId}, MaxConcurrency: {MaxConcurrency}, PollingIntervalSeconds: {PollingIntervalSeconds})",
            _workerInstanceId, maxConcurrency, _options.PollingIntervalSeconds);

        // Initial startup recovery (resilient to transient DB unavailability).
        await SafeRecoverDueJobsAsync(stoppingToken);

        var workers = Enumerable.Range(1, maxConcurrency)
            .Select(workerNumber => RunWorkerAsync(workerNumber, stoppingToken))
            .ToList();

        var sweeper = RunRecoverySweeperAsync(stoppingToken);

        await Task.WhenAll(workers.Append(sweeper));

        _logger.LogInformation(
            "BackgroundJobProcessorService stopped cleanly (WorkerInstanceId: {WorkerInstanceId})",
            _workerInstanceId);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "BackgroundJobProcessorService graceful shutdown initiated (WorkerInstanceId: {WorkerInstanceId}, TimeoutSeconds: {TimeoutSeconds})",
            _workerInstanceId, _options.ShutdownTimeoutSeconds);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, _options.ShutdownTimeoutSeconds)));

        await base.StopAsync(timeoutCts.Token);
    }

    private async Task RunWorkerAsync(int workerNumber, CancellationToken stoppingToken)
    {
        var workerId = $"{_workerInstanceId}-w{workerNumber}";
        if (workerId.Length > 128) workerId = workerId[..128];

        while (!stoppingToken.IsCancellationRequested)
        {
            int jobId;
            try
            {
                jobId = await _queue.Reader.ReadAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            if (stoppingToken.IsCancellationRequested)
                break;

            await ProcessSingleJobAsync(jobId, workerId, stoppingToken);
        }
    }

    private async Task RunRecoverySweeperAsync(CancellationToken stoppingToken)
    {
        var baseDelay = TimeSpan.FromSeconds(Math.Max(1, _options.PollingIntervalSeconds));
        var consecutiveFailures = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = consecutiveFailures == 0
                ? baseDelay
                : TimeSpan.FromSeconds(Math.Min(30, baseDelay.TotalSeconds * Math.Pow(2, Math.Min(consecutiveFailures, 4))));

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            var succeeded = await SafeRecoverDueJobsAsync(stoppingToken);
            consecutiveFailures = succeeded ? 0 : consecutiveFailures + 1;
        }
    }

    private async Task<bool> SafeRecoverDueJobsAsync(CancellationToken stoppingToken)
    {
        if (stoppingToken.IsCancellationRequested)
            return true;

        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var repository = scope.ServiceProvider.GetRequiredService<IBackgroundJobRepository>();

            var finalized = await repository.FinalizePendingCancellationsAsync(stoppingToken);
            if (finalized > 0)
            {
                _logger.LogInformation("Finalized {Count} pending cancellation requests during recovery sweep.", finalized);
            }

            var batchLimit = Math.Max(10, _options.MaxConcurrency * 4);
            var dueJobIds = await repository.GetDueJobIdsAsync(batchLimit, DateTime.UtcNow, stoppingToken);

            foreach (var jobId in dueJobIds)
            {
                if (stoppingToken.IsCancellationRequested)
                    break;

                if (_cancellationRegistry.IsRunning(jobId))
                    continue;

                await _queue.EnqueueAsync(jobId, stoppingToken);
            }

            return true;
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Recovery sweep failed (likely transient database unavailability); will retry with backoff.");
            return false;
        }
    }

    private async Task ProcessSingleJobAsync(int jobId, string workerId, CancellationToken stoppingToken)
    {
        var leaseDuration = TimeSpan.FromSeconds(Math.Max(10, _options.LeaseDurationSeconds));
        BackgroundJob? claimedJob;

        try
        {
            await using var claimScope = _scopeFactory.CreateAsyncScope();
            var repository = claimScope.ServiceProvider.GetRequiredService<IBackgroundJobRepository>();
            claimedJob = await repository.TryClaimJobAsync(jobId, workerId, leaseDuration, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to claim job {JobId} due to persistence error; recovery sweeper will retry.", jobId);
            return;
        }

        if (claimedJob is null)
            return;

        using var _1 = LogContext.PushProperty("CorrelationId", claimedJob.CorrelationId);
        using var _2 = LogContext.PushProperty("JobId", claimedJob.Id);
        using var _3 = LogContext.PushProperty("JobType", claimedJob.JobType);

        var jobCts = _cancellationRegistry.Register(claimedJob.Id, stoppingToken);
        using var heartbeatStopCts = CancellationTokenSource.CreateLinkedTokenSource(jobCts.Token);
        var heartbeatTask = RunLeaseHeartbeatAsync(claimedJob.Id, workerId, leaseDuration, jobCts, heartbeatStopCts.Token);

        try
        {
            _logger.LogInformation(
                "Executing job {JobId} ({JobType}) on worker {WorkerId} (Attempt {Attempt}/{MaxAttempts})",
                claimedJob.Id, claimedJob.JobType, workerId, claimedJob.RetryCount + 1, claimedJob.MaxRetries + 1);

            await using var execScope = _scopeFactory.CreateAsyncScope();
            var handler = _handlerRegistry.ResolveHandler(execScope.ServiceProvider, claimedJob.JobType);

            var context = new BackgroundJobContext
            {
                JobId = claimedJob.Id,
                JobType = claimedJob.JobType,
                RawPayload = claimedJob.Payload,
                CorrelationId = claimedJob.CorrelationId,
                IdempotencyKey = claimedJob.IdempotencyKey,
                RetryCount = claimedJob.RetryCount,
                MaxRetries = claimedJob.MaxRetries,
                WorkerId = workerId,
                CreatedByUserId = claimedJob.CreatedByUserId
            };

            await handler.ExecuteAsync(context, jobCts.Token);

            await StopHeartbeatAsync(heartbeatStopCts, heartbeatTask);

            await PersistWithRetryAsync(async ct =>
            {
                await using var completeScope = _scopeFactory.CreateAsyncScope();
                var repo = completeScope.ServiceProvider.GetRequiredService<IBackgroundJobRepository>();
                await repo.MarkCompletedAsync(claimedJob.Id, workerId, ct);
            });

            _logger.LogInformation("Job {JobId} ({JobType}) completed successfully.", claimedJob.Id, claimedJob.JobType);
        }
        catch (OperationCanceledException)
        {
            await StopHeartbeatAsync(heartbeatStopCts, heartbeatTask);
            await HandleCancellationOutcomeAsync(claimedJob, workerId, stoppingToken);
        }
        catch (Exception ex)
        {
            await StopHeartbeatAsync(heartbeatStopCts, heartbeatTask);
            await HandleFailureOutcomeAsync(claimedJob, workerId, ex);
        }
        finally
        {
            _cancellationRegistry.Unregister(claimedJob.Id, jobCts);
        }
    }

    private async Task RunLeaseHeartbeatAsync(
        int jobId,
        string workerId,
        TimeSpan leaseDuration,
        CancellationTokenSource jobCts,
        CancellationToken heartbeatToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Clamp(_options.LeaseRenewalIntervalSeconds, 2, (int)Math.Max(2, leaseDuration.TotalSeconds / 2)));

        while (!heartbeatToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(interval, heartbeatToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var repo = scope.ServiceProvider.GetRequiredService<IBackgroundJobRepository>();
                var renewed = await repo.RenewLeaseAsync(jobId, workerId, leaseDuration, heartbeatToken);

                if (!renewed)
                {
                    _logger.LogWarning(
                        "Lease lost or cancellation requested for job {JobId}; signalling cooperative cancellation.",
                        jobId);
                    try { jobCts.Cancel(); } catch (ObjectDisposedException) { }
                    break;
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Transient failure renewing lease for job {JobId}.", jobId);
            }
        }
    }

    private static async Task StopHeartbeatAsync(CancellationTokenSource heartbeatStopCts, Task heartbeatTask)
    {
        try
        {
            heartbeatStopCts.Cancel();
            await heartbeatTask;
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async Task HandleCancellationOutcomeAsync(BackgroundJob claimedJob, string workerId, CancellationToken stoppingToken)
    {
        try
        {
            await PersistWithRetryAsync(async ct =>
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var repo = scope.ServiceProvider.GetRequiredService<IBackgroundJobRepository>();

                var latest = await repo.GetByIdAsync(claimedJob.Id, ct);
                if (latest is not null && latest.CancellationRequested)
                {
                    await repo.MarkCancelledAsync(claimedJob.Id, workerId, "Job cancelled during execution.", ct);
                    _logger.LogInformation("Job {JobId} ({JobType}) transitioned to Cancelled.", claimedJob.Id, claimedJob.JobType);
                    return;
                }

                if (stoppingToken.IsCancellationRequested)
                {
                    await repo.ReleaseLeaseForShutdownAsync(claimedJob.Id, workerId, ct);
                    _logger.LogWarning(
                        "Job {JobId} ({JobType}) interrupted by host shutdown; lease released back to Pending for recovery.",
                        claimedJob.Id, claimedJob.JobType);
                    return;
                }

                await repo.MarkCancelledAsync(claimedJob.Id, workerId, "Job cancelled during execution.", ct);
                _logger.LogInformation("Job {JobId} ({JobType}) transitioned to Cancelled.", claimedJob.Id, claimedJob.JobType);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unable to persist cancellation/shutdown transition for job {JobId}; lease expiry will recover it.", claimedJob.Id);
        }
    }

    private async Task HandleFailureOutcomeAsync(BackgroundJob claimedJob, string workerId, Exception exception)
    {
        var canRetry = claimedJob.RetryCount < claimedJob.MaxRetries;
        var updatedRetryCount = canRetry ? claimedJob.RetryCount + 1 : claimedJob.RetryCount;
        DateTime? nextRetryAt = canRetry ? DateTime.UtcNow.Add(CalculateExponentialBackoff(updatedRetryCount)) : null;

        try
        {
            await PersistWithRetryAsync(async ct =>
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var repo = scope.ServiceProvider.GetRequiredService<IBackgroundJobRepository>();

                await repo.MarkFailedOrScheduleRetryAsync(
                    claimedJob.Id,
                    workerId,
                    $"{exception.GetType().Name}: {exception.Message}",
                    nextRetryAt,
                    updatedRetryCount,
                    isTerminalFailure: !canRetry,
                    ct);
            });

            if (canRetry)
            {
                _logger.LogWarning(exception,
                    "Job {JobId} ({JobType}) failed; scheduled retry {RetryCount}/{MaxRetries} at {NextRetryAt:O}.",
                    claimedJob.Id, claimedJob.JobType, updatedRetryCount, claimedJob.MaxRetries, nextRetryAt);
            }
            else
            {
                _logger.LogError(exception,
                    "Job {JobId} ({JobType}) permanently failed after {RetryCount} retries.",
                    claimedJob.Id, claimedJob.JobType, claimedJob.RetryCount);
            }
        }
        catch (Exception persistEx)
        {
            _logger.LogError(persistEx, "Failed to persist failure outcome for job {JobId}; lease expiry will recover it.", claimedJob.Id);
        }
    }

    internal TimeSpan CalculateExponentialBackoff(int retryAttempt)
    {
        var baseSeconds = Math.Max(1, _options.BaseRetryDelaySeconds);
        var maxSeconds = Math.Max(baseSeconds, _options.MaxRetryDelaySeconds);
        var rawSeconds = baseSeconds * Math.Pow(2, Math.Max(0, retryAttempt - 1));
        var cappedSeconds = Math.Min(maxSeconds, rawSeconds);
        var jitterSeconds = cappedSeconds * 0.1 * Random.Shared.NextDouble();
        return TimeSpan.FromSeconds(Math.Min(maxSeconds, cappedSeconds + jitterSeconds));
    }

    private async Task PersistWithRetryAsync(Func<CancellationToken, Task> operation)
    {
        const int maxAttempts = 3;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await operation(cts.Token);
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                _logger.LogWarning(ex, "Transient persistence failure on attempt {Attempt}/{MaxAttempts}; retrying.", attempt, maxAttempts);
                await Task.Delay(TimeSpan.FromMilliseconds(200 * attempt));
            }
        }
    }
}
