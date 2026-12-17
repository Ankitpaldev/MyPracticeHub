using MyPracticeHub.Models.DTOs.Jobs;
using MyPracticeHub.Models.Entities;

namespace MyPracticeHub.Mapping;

public static class BackgroundJobMappings
{
    public static BackgroundJobDto ToDto(this BackgroundJob job) =>
        new()
        {
            Id = job.Id,
            JobType = job.JobType,
            Payload = job.Payload,
            Status = job.Status,
            Priority = job.Priority,
            RetryCount = job.RetryCount,
            MaxRetries = job.MaxRetries,
            CreatedAt = job.CreatedAt,
            StartedAt = job.StartedAt,
            CompletedAt = job.CompletedAt,
            NextRetryAt = job.NextRetryAt,
            LastError = job.LastError,
            CorrelationId = job.CorrelationId,
            IdempotencyKey = job.IdempotencyKey,
            LockedBy = job.LockedBy,
            LockedUntil = job.LockedUntil,
            CancellationRequested = job.CancellationRequested,
            CreatedByUserId = job.CreatedByUserId
        };
}
