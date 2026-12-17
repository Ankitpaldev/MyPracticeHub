using Microsoft.EntityFrameworkCore;
using MyPracticeHub.Data;
using MyPracticeHub.Helpers;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Jobs;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Models.Enums;
using MyPracticeHub.Repositories.Interfaces;

namespace MyPracticeHub.Repositories.Implementations;

public sealed class BackgroundJobRepository : IBackgroundJobRepository
{
    private const int MaxErrorLength = 4000;

    // Synchronizes atomic state transitions when running against the non-relational EF Core InMemory provider in unit tests.
    private static readonly SemaphoreSlim InMemoryLock = new(1, 1);

    private readonly ApplicationDbContext _context;

    public BackgroundJobRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    private bool IsSqlServer => _context.Database.IsSqlServer();

    public Task<BackgroundJob?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        _context.BackgroundJobs
            .AsNoTracking()
            .FirstOrDefaultAsync(j => j.Id == id, cancellationToken);

    public Task<BackgroundJob?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default)
    {
        var normalized = idempotencyKey.Trim();
        return _context.BackgroundJobs
            .AsNoTracking()
            .FirstOrDefaultAsync(j => j.IdempotencyKey == normalized, cancellationToken);
    }

    public async Task<(BackgroundJob Job, bool Created)> CreateOrGetByIdempotencyKeyAsync(
        BackgroundJob job,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(job.IdempotencyKey))
        {
            job.IdempotencyKey = job.IdempotencyKey.Trim();

            if (!IsSqlServer)
            {
                await InMemoryLock.WaitAsync(cancellationToken);
                try
                {
                    var existingInMem = await GetByIdempotencyKeyAsync(job.IdempotencyKey, cancellationToken);
                    if (existingInMem is not null)
                        return (existingInMem, false);

                    await _context.BackgroundJobs.AddAsync(job, cancellationToken);
                    await _context.SaveChangesAsync(cancellationToken);
                    _context.Entry(job).State = EntityState.Detached;
                    return (job, true);
                }
                finally
                {
                    InMemoryLock.Release();
                }
            }

            var existing = await GetByIdempotencyKeyAsync(job.IdempotencyKey, cancellationToken);
            if (existing is not null)
                return (existing, false);
        }

        try
        {
            await _context.BackgroundJobs.AddAsync(job, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            _context.Entry(job).State = EntityState.Detached;
            return (job, true);
        }
        catch (DbUpdateException) when (!string.IsNullOrWhiteSpace(job.IdempotencyKey))
        {
            _context.Entry(job).State = EntityState.Detached;

            var winner = await GetByIdempotencyKeyAsync(job.IdempotencyKey, cancellationToken);
            if (winner is not null)
                return (winner, false);

            throw;
        }
    }

    public async Task<PagedResult<BackgroundJob>> GetPagedAsync(
        JobFilterQueryDto filter,
        CancellationToken cancellationToken = default)
    {
        var query = _context.BackgroundJobs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            if (int.TryParse(term.TrimStart('#'), out var parsedId))
            {
                query = query.Where(j =>
                    j.Id == parsedId ||
                    j.CorrelationId.Contains(term) ||
                    (j.IdempotencyKey != null && j.IdempotencyKey.Contains(term)));
            }
            else
            {
                query = query.Where(j =>
                    j.JobType.Contains(term) ||
                    j.CorrelationId.Contains(term) ||
                    j.Payload.Contains(term) ||
                    (j.IdempotencyKey != null && j.IdempotencyKey.Contains(term)) ||
                    (j.LastError != null && j.LastError.Contains(term)));
            }
        }

        if (!string.IsNullOrWhiteSpace(filter.JobType))
        {
            var jobType = filter.JobType.Trim();
            query = query.Where(j => j.JobType == jobType);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(j => j.Status == filter.Status.Value);
        }

        query = ApplySorting(query, filter.SortBy, filter.SortDirection);

        var pageNumber = Math.Max(1, filter.PageNumber);
        var pageSize = Math.Clamp(filter.PageSize, 1, AppConstants.Pagination.MaxPageSize);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<BackgroundJob>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<JobSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var grouped = await _context.BackgroundJobs
            .AsNoTracking()
            .GroupBy(j => j.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var jobTypes = await _context.BackgroundJobs
            .AsNoTracking()
            .Select(j => j.JobType)
            .Distinct()
            .OrderBy(t => t)
            .ToListAsync(cancellationToken);

        int CountFor(JobStatus status) => grouped.FirstOrDefault(x => x.Status == status)?.Count ?? 0;

        var pending = CountFor(JobStatus.Pending);
        var processing = CountFor(JobStatus.Processing);
        var completed = CountFor(JobStatus.Completed);
        var failed = CountFor(JobStatus.Failed);
        var cancelled = CountFor(JobStatus.Cancelled);

        return new JobSummaryDto
        {
            TotalCount = pending + processing + completed + failed + cancelled,
            PendingCount = pending,
            ProcessingCount = processing,
            CompletedCount = completed,
            FailedCount = failed,
            CancelledCount = cancelled,
            JobTypes = jobTypes
        };
    }

    public async Task<IReadOnlyList<int>> GetDueJobIdsAsync(
        int maxCount,
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        var limit = Math.Max(1, maxCount);

        return await _context.BackgroundJobs
            .AsNoTracking()
            .Where(j =>
                !j.CancellationRequested &&
                ((j.Status == JobStatus.Pending && (j.NextRetryAt == null || j.NextRetryAt <= utcNow)) ||
                 (j.Status == JobStatus.Processing && j.LockedUntil != null && j.LockedUntil < utcNow)))
            .OrderByDescending(j => j.Priority)
            .ThenBy(j => j.CreatedAt)
            .Select(j => j.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<BackgroundJob?> TryClaimJobAsync(
        int jobId,
        string workerId,
        TimeSpan leaseDuration,
        CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;
        var lockedUntil = utcNow.Add(leaseDuration);

        if (IsSqlServer)
        {
            var pendingStatus = (int)JobStatus.Pending;
            var processingStatus = (int)JobStatus.Processing;

            var affected = await _context.Database.ExecuteSqlAsync($@"
                UPDATE [BackgroundJobs]
                SET [Status] = {processingStatus},
                    [LockedBy] = {workerId},
                    [LockedUntil] = {lockedUntil},
                    [StartedAt] = COALESCE([StartedAt], {utcNow}),
                    [NextRetryAt] = NULL
                WHERE [Id] = {jobId}
                  AND [CancellationRequested] = 0
                  AND (
                      ([Status] = {pendingStatus} AND ([NextRetryAt] IS NULL OR [NextRetryAt] <= {utcNow}))
                      OR
                      ([Status] = {processingStatus} AND [LockedUntil] IS NOT NULL AND [LockedUntil] < {utcNow})
                  )", cancellationToken);

            if (affected != 1)
                return null;

            return await _context.BackgroundJobs
                .AsNoTracking()
                .FirstOrDefaultAsync(j => j.Id == jobId && j.LockedBy == workerId, cancellationToken);
        }

        await InMemoryLock.WaitAsync(cancellationToken);
        try
        {
            var job = await _context.BackgroundJobs.FirstOrDefaultAsync(j => j.Id == jobId, cancellationToken);
            if (job is null || job.CancellationRequested)
                return null;

            var canClaimPending = job.Status == JobStatus.Pending &&
                                  (job.NextRetryAt is null || job.NextRetryAt <= utcNow);
            var canReclaimStale = job.Status == JobStatus.Processing &&
                                  job.LockedUntil.HasValue && job.LockedUntil.Value < utcNow;

            if (!canClaimPending && !canReclaimStale)
                return null;

            job.Status = JobStatus.Processing;
            job.LockedBy = workerId;
            job.LockedUntil = lockedUntil;
            job.StartedAt ??= utcNow;
            job.NextRetryAt = null;

            await _context.SaveChangesAsync(cancellationToken);
            _context.Entry(job).State = EntityState.Detached;
            return job;
        }
        finally
        {
            InMemoryLock.Release();
        }
    }

    public async Task<bool> RenewLeaseAsync(
        int jobId,
        string workerId,
        TimeSpan leaseDuration,
        CancellationToken cancellationToken = default)
    {
        var lockedUntil = DateTime.UtcNow.Add(leaseDuration);

        if (IsSqlServer)
        {
            var affected = await _context.BackgroundJobs
                .Where(j => j.Id == jobId
                            && j.LockedBy == workerId
                            && j.Status == JobStatus.Processing
                            && !j.CancellationRequested)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(j => j.LockedUntil, lockedUntil),
                    cancellationToken);

            return affected == 1;
        }

        await InMemoryLock.WaitAsync(cancellationToken);
        try
        {
            var job = await _context.BackgroundJobs.FirstOrDefaultAsync(j => j.Id == jobId, cancellationToken);
            if (job is null
                || job.LockedBy != workerId
                || job.Status != JobStatus.Processing
                || job.CancellationRequested)
            {
                return false;
            }

            job.LockedUntil = lockedUntil;
            await _context.SaveChangesAsync(cancellationToken);
            _context.Entry(job).State = EntityState.Detached;
            return true;
        }
        finally
        {
            InMemoryLock.Release();
        }
    }

    public async Task<bool> MarkCompletedAsync(
        int jobId,
        string workerId,
        CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;

        if (IsSqlServer)
        {
            var affected = await _context.BackgroundJobs
                .Where(j => j.Id == jobId && j.LockedBy == workerId && j.Status == JobStatus.Processing)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(j => j.Status, JobStatus.Completed)
                    .SetProperty(j => j.CompletedAt, utcNow)
                    .SetProperty(j => j.NextRetryAt, (DateTime?)null)
                    .SetProperty(j => j.LastError, (string?)null)
                    .SetProperty(j => j.LockedBy, (string?)null)
                    .SetProperty(j => j.LockedUntil, (DateTime?)null),
                    cancellationToken);

            return affected == 1;
        }

        await InMemoryLock.WaitAsync(cancellationToken);
        try
        {
            var job = await _context.BackgroundJobs.FirstOrDefaultAsync(j => j.Id == jobId, cancellationToken);
            if (job is null || job.LockedBy != workerId || job.Status != JobStatus.Processing)
                return false;

            job.Status = JobStatus.Completed;
            job.CompletedAt = utcNow;
            job.NextRetryAt = null;
            job.LastError = null;
            job.LockedBy = null;
            job.LockedUntil = null;

            await _context.SaveChangesAsync(cancellationToken);
            _context.Entry(job).State = EntityState.Detached;
            return true;
        }
        finally
        {
            InMemoryLock.Release();
        }
    }

    public async Task<bool> MarkFailedOrScheduleRetryAsync(
        int jobId,
        string workerId,
        string errorMessage,
        DateTime? nextRetryAt,
        int updatedRetryCount,
        bool isTerminalFailure,
        CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;
        var truncatedError = TruncateError(errorMessage);
        var targetStatus = isTerminalFailure ? JobStatus.Failed : JobStatus.Pending;
        DateTime? completedAt = isTerminalFailure ? utcNow : null;

        if (IsSqlServer)
        {
            var affected = await _context.BackgroundJobs
                .Where(j => j.Id == jobId && j.LockedBy == workerId && j.Status == JobStatus.Processing)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(j => j.Status, targetStatus)
                    .SetProperty(j => j.RetryCount, updatedRetryCount)
                    .SetProperty(j => j.LastError, truncatedError)
                    .SetProperty(j => j.NextRetryAt, nextRetryAt)
                    .SetProperty(j => j.CompletedAt, completedAt)
                    .SetProperty(j => j.LockedBy, (string?)null)
                    .SetProperty(j => j.LockedUntil, (DateTime?)null),
                    cancellationToken);

            return affected == 1;
        }

        await InMemoryLock.WaitAsync(cancellationToken);
        try
        {
            var job = await _context.BackgroundJobs.FirstOrDefaultAsync(j => j.Id == jobId, cancellationToken);
            if (job is null || job.LockedBy != workerId || job.Status != JobStatus.Processing)
                return false;

            job.Status = targetStatus;
            job.RetryCount = updatedRetryCount;
            job.LastError = truncatedError;
            job.NextRetryAt = nextRetryAt;
            job.CompletedAt = completedAt;
            job.LockedBy = null;
            job.LockedUntil = null;

            await _context.SaveChangesAsync(cancellationToken);
            _context.Entry(job).State = EntityState.Detached;
            return true;
        }
        finally
        {
            InMemoryLock.Release();
        }
    }

    public async Task<bool> MarkCancelledAsync(
        int jobId,
        string workerId,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;
        var truncatedReason = string.IsNullOrWhiteSpace(reason) ? null : TruncateError(reason);

        if (IsSqlServer)
        {
            var affected = await _context.BackgroundJobs
                .Where(j => j.Id == jobId && j.LockedBy == workerId && j.Status == JobStatus.Processing)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(j => j.Status, JobStatus.Cancelled)
                    .SetProperty(j => j.CancellationRequested, true)
                    .SetProperty(j => j.CompletedAt, utcNow)
                    .SetProperty(j => j.NextRetryAt, (DateTime?)null)
                    .SetProperty(j => j.LastError, truncatedReason)
                    .SetProperty(j => j.LockedBy, (string?)null)
                    .SetProperty(j => j.LockedUntil, (DateTime?)null),
                    cancellationToken);

            return affected == 1;
        }

        await InMemoryLock.WaitAsync(cancellationToken);
        try
        {
            var job = await _context.BackgroundJobs.FirstOrDefaultAsync(j => j.Id == jobId, cancellationToken);
            if (job is null || job.LockedBy != workerId || job.Status != JobStatus.Processing)
                return false;

            job.Status = JobStatus.Cancelled;
            job.CancellationRequested = true;
            job.CompletedAt = utcNow;
            job.NextRetryAt = null;
            if (truncatedReason is not null)
                job.LastError = truncatedReason;
            job.LockedBy = null;
            job.LockedUntil = null;

            await _context.SaveChangesAsync(cancellationToken);
            _context.Entry(job).State = EntityState.Detached;
            return true;
        }
        finally
        {
            InMemoryLock.Release();
        }
    }

    public async Task<bool> ReleaseLeaseForShutdownAsync(
        int jobId,
        string workerId,
        CancellationToken cancellationToken = default)
    {
        if (IsSqlServer)
        {
            var affected = await _context.BackgroundJobs
                .Where(j => j.Id == jobId && j.LockedBy == workerId && j.Status == JobStatus.Processing)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(j => j.Status, JobStatus.Pending)
                    .SetProperty(j => j.LockedBy, (string?)null)
                    .SetProperty(j => j.LockedUntil, (DateTime?)null)
                    .SetProperty(j => j.NextRetryAt, (DateTime?)null),
                    cancellationToken);

            return affected == 1;
        }

        await InMemoryLock.WaitAsync(cancellationToken);
        try
        {
            var job = await _context.BackgroundJobs.FirstOrDefaultAsync(j => j.Id == jobId, cancellationToken);
            if (job is null || job.LockedBy != workerId || job.Status != JobStatus.Processing)
                return false;

            job.Status = JobStatus.Pending;
            job.LockedBy = null;
            job.LockedUntil = null;
            job.NextRetryAt = null;

            await _context.SaveChangesAsync(cancellationToken);
            _context.Entry(job).State = EntityState.Detached;
            return true;
        }
        finally
        {
            InMemoryLock.Release();
        }
    }

    public async Task<BackgroundJob> RequestCancelAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;

        if (IsSqlServer)
        {
            // Atomically cancel if Pending.
            var pendingAffected = await _context.BackgroundJobs
                .Where(j => j.Id == id && j.Status == JobStatus.Pending)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(j => j.CancellationRequested, true)
                    .SetProperty(j => j.Status, JobStatus.Cancelled)
                    .SetProperty(j => j.CompletedAt, utcNow)
                    .SetProperty(j => j.NextRetryAt, (DateTime?)null)
                    .SetProperty(j => j.LastError, "Cancelled before execution."),
                    cancellationToken);

            if (pendingAffected == 1)
            {
                return (await GetByIdAsync(id, cancellationToken))!;
            }

            // Otherwise flag Processing job for cooperative cancellation.
            var processingAffected = await _context.BackgroundJobs
                .Where(j => j.Id == id && j.Status == JobStatus.Processing)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(j => j.CancellationRequested, true),
                    cancellationToken);

            var current = await GetByIdAsync(id, cancellationToken)
                ?? throw new NotFoundException($"Background job '{id}' was not found.");

            if (processingAffected == 0 &&
                current.Status is JobStatus.Completed or JobStatus.Failed or JobStatus.Cancelled)
            {
                throw new ConflictException($"Job '{id}' is already in terminal state '{current.Status}' and cannot be cancelled.");
            }

            return current;
        }

        await InMemoryLock.WaitAsync(cancellationToken);
        try
        {
            var job = await _context.BackgroundJobs.FirstOrDefaultAsync(j => j.Id == id, cancellationToken)
                ?? throw new NotFoundException($"Background job '{id}' was not found.");

            if (job.Status is JobStatus.Completed or JobStatus.Failed or JobStatus.Cancelled)
            {
                throw new ConflictException($"Job '{id}' is already in terminal state '{job.Status}' and cannot be cancelled.");
            }

            job.CancellationRequested = true;
            if (job.Status == JobStatus.Pending)
            {
                job.Status = JobStatus.Cancelled;
                job.CompletedAt = utcNow;
                job.NextRetryAt = null;
                job.LastError = "Cancelled before execution.";
            }

            await _context.SaveChangesAsync(cancellationToken);
            _context.Entry(job).State = EntityState.Detached;
            return job;
        }
        finally
        {
            InMemoryLock.Release();
        }
    }

    public async Task<BackgroundJob> RetryJobAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (IsSqlServer)
        {
            var affected = await _context.BackgroundJobs
                .Where(j => j.Id == id && j.Status == JobStatus.Failed)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(j => j.Status, JobStatus.Pending)
                    .SetProperty(j => j.RetryCount, 0)
                    .SetProperty(j => j.NextRetryAt, (DateTime?)null)
                    .SetProperty(j => j.StartedAt, (DateTime?)null)
                    .SetProperty(j => j.CompletedAt, (DateTime?)null)
                    .SetProperty(j => j.LastError, (string?)null)
                    .SetProperty(j => j.CancellationRequested, false)
                    .SetProperty(j => j.LockedBy, (string?)null)
                    .SetProperty(j => j.LockedUntil, (DateTime?)null),
                    cancellationToken);

            var current = await GetByIdAsync(id, cancellationToken)
                ?? throw new NotFoundException($"Background job '{id}' was not found.");

            if (affected == 0)
            {
                throw new ConflictException($"Only failed jobs can be retried. Current status is '{current.Status}'.");
            }

            return current;
        }

        await InMemoryLock.WaitAsync(cancellationToken);
        try
        {
            var job = await _context.BackgroundJobs.FirstOrDefaultAsync(j => j.Id == id, cancellationToken)
                ?? throw new NotFoundException($"Background job '{id}' was not found.");

            if (job.Status != JobStatus.Failed)
            {
                throw new ConflictException($"Only failed jobs can be retried. Current status is '{job.Status}'.");
            }

            job.Status = JobStatus.Pending;
            job.RetryCount = 0;
            job.NextRetryAt = null;
            job.StartedAt = null;
            job.CompletedAt = null;
            job.LastError = null;
            job.CancellationRequested = false;
            job.LockedBy = null;
            job.LockedUntil = null;

            await _context.SaveChangesAsync(cancellationToken);
            _context.Entry(job).State = EntityState.Detached;
            return job;
        }
        finally
        {
            InMemoryLock.Release();
        }
    }

    public async Task<int> FinalizePendingCancellationsAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;

        if (IsSqlServer)
        {
            return await _context.BackgroundJobs
                .Where(j => j.Status == JobStatus.Pending && j.CancellationRequested)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(j => j.Status, JobStatus.Cancelled)
                    .SetProperty(j => j.CompletedAt, utcNow)
                    .SetProperty(j => j.NextRetryAt, (DateTime?)null),
                    cancellationToken);
        }

        await InMemoryLock.WaitAsync(cancellationToken);
        try
        {
            var jobs = await _context.BackgroundJobs
                .Where(j => j.Status == JobStatus.Pending && j.CancellationRequested)
                .ToListAsync(cancellationToken);

            foreach (var job in jobs)
            {
                job.Status = JobStatus.Cancelled;
                job.CompletedAt = utcNow;
                job.NextRetryAt = null;
            }

            if (jobs.Count > 0)
                await _context.SaveChangesAsync(cancellationToken);

            foreach (var job in jobs)
                _context.Entry(job).State = EntityState.Detached;

            return jobs.Count;
        }
        finally
        {
            InMemoryLock.Release();
        }
    }

    private static IQueryable<BackgroundJob> ApplySorting(IQueryable<BackgroundJob> query, string sortBy, string sortDirection)
    {
        var isAsc = string.Equals(sortDirection, "asc", StringComparison.OrdinalIgnoreCase);

        return sortBy.ToLowerInvariant() switch
        {
            "jobtype" => isAsc ? query.OrderBy(j => j.JobType) : query.OrderByDescending(j => j.JobType),
            "status" => isAsc ? query.OrderBy(j => j.Status) : query.OrderByDescending(j => j.Status),
            "priority" => isAsc ? query.OrderBy(j => j.Priority) : query.OrderByDescending(j => j.Priority),
            "retrycount" => isAsc ? query.OrderBy(j => j.RetryCount) : query.OrderByDescending(j => j.RetryCount),
            "startedat" => isAsc ? query.OrderBy(j => j.StartedAt) : query.OrderByDescending(j => j.StartedAt),
            "completedat" => isAsc ? query.OrderBy(j => j.CompletedAt) : query.OrderByDescending(j => j.CompletedAt),
            _ => isAsc ? query.OrderBy(j => j.CreatedAt) : query.OrderByDescending(j => j.CreatedAt)
        };
    }

    private static string TruncateError(string error) =>
        error.Length <= MaxErrorLength ? error : error[..MaxErrorLength];
}
