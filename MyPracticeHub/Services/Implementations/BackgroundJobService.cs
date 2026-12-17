using System.Text.Json;
using Microsoft.Extensions.Options;
using MyPracticeHub.Helpers;
using MyPracticeHub.Mapping;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Jobs;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Models.Enums;
using MyPracticeHub.Repositories.Interfaces;
using MyPracticeHub.Services.BackgroundJobs.Abstractions;
using MyPracticeHub.Services.BackgroundJobs.Engine;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Services.Implementations;

public sealed class BackgroundJobService : IBackgroundJobService
{
    private readonly IBackgroundJobRepository _repository;
    private readonly IBackgroundJobQueue _queue;
    private readonly IBackgroundJobHandlerRegistry _handlerRegistry;
    private readonly IBackgroundJobCancellationRegistry _cancellationRegistry;
    private readonly BackgroundJobOptions _options;
    private readonly ILogger<BackgroundJobService> _logger;

    public BackgroundJobService(IBackgroundJobRepository repository,IBackgroundJobQueue queue,IBackgroundJobHandlerRegistry handlerRegistry,
        IBackgroundJobCancellationRegistry cancellationRegistry,IOptions<BackgroundJobOptions> options,ILogger<BackgroundJobService> logger)
    {
        _repository = repository;
        _queue = queue;
        _handlerRegistry = handlerRegistry;
        _cancellationRegistry = cancellationRegistry;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<(BackgroundJobDto Job, bool Created)> SubmitJobAsync(SubmitJobDto dto,string? userId,CancellationToken cancellationToken = default)
    {
        if (!_handlerRegistry.TryGetCanonicalJobType(dto.JobType, out var canonicalJobType))
        {
            throw new BadRequestException($"Unsupported job type '{dto.JobType}'.");
        }



        var payloadJson = NormalizePayloadJson(dto.Payload);
        var correlationId = string.IsNullOrWhiteSpace(dto.CorrelationId)? Guid.NewGuid().ToString("N"): dto.CorrelationId.Trim();
        var idempotencyKey = string.IsNullOrWhiteSpace(dto.IdempotencyKey)
            ? null
            : dto.IdempotencyKey.Trim();

        if (idempotencyKey is not null && idempotencyKey.Length > 128)
        {
            throw new BadRequestException("IdempotencyKey cannot exceed 128 characters.");
        }

        var job = new BackgroundJob
        {
            JobType = canonicalJobType,
            Payload = payloadJson,
            Status = JobStatus.Pending,
            Priority = Math.Clamp(dto.Priority, 0, 100),
            RetryCount = 0,
            MaxRetries = dto.MaxRetries ?? Math.Max(0, _options.DefaultMaxRetries),
            CreatedAt = DateTime.UtcNow,
            CorrelationId = correlationId,
            IdempotencyKey = idempotencyKey,
            CreatedByUserId = userId
        };
        var (persisted, created) = await _repository.CreateOrGetByIdempotencyKeyAsync(job, cancellationToken);
        if (created)
        {
            var enqueued = await _queue.EnqueueAsync(persisted.Id, cancellationToken);
            _logger.LogInformation("Submitted job {JobId} ({JobType}, Priority: {Priority}, CorrelationId: {CorrelationId}, IdempotencyKey: {IdempotencyKey}, ImmediateChannelPush: {Enqueued})",
                persisted.Id, persisted.JobType, persisted.Priority, persisted.CorrelationId, persisted.IdempotencyKey, enqueued);
        }
        else
        {
            _logger.LogInformation(
                "Idempotent replay for job {JobId} ({JobType}, IdempotencyKey: {IdempotencyKey}, Status: {Status})",
                persisted.Id, persisted.JobType, persisted.IdempotencyKey, persisted.Status);
        }

        return (persisted.ToDto(), created);
    }

    public async Task<PagedResult<BackgroundJobDto>> GetPagedAsync(JobFilterQueryDto filter,CancellationToken cancellationToken = default)
    {
        var paged = await _repository.GetPagedAsync(filter, cancellationToken);
        return new PagedResult<BackgroundJobDto>
        {
            Items = paged.Items.Select(j => j.ToDto()).ToList(),
            PageNumber = paged.PageNumber,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };
    }

    public async Task<BackgroundJobDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var job = await _repository.GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException($"Background job '{id}' was not found.");
        return job.ToDto();
    }

    public Task<JobSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default) =>
        _repository.GetSummaryAsync(cancellationToken);

    public async Task<BackgroundJobDto> RetryJobAsync(int id, CancellationToken cancellationToken = default)
    {
        var retried = await _repository.RetryJobAsync(id, cancellationToken);
        await _queue.EnqueueAsync(retried.Id, cancellationToken);

        _logger.LogInformation(
            "Manual retry queued for job {JobId} ({JobType}, CorrelationId: {CorrelationId})",
            retried.Id, retried.JobType, retried.CorrelationId);

        return retried.ToDto();
    }

    public async Task<BackgroundJobDto> CancelJobAsync(int id, CancellationToken cancellationToken = default)
    {
        var updated = await _repository.RequestCancelAsync(id, cancellationToken);
        var signalledLocal = _cancellationRegistry.TryCancel(id);

        _logger.LogInformation(
            "Cancellation requested for job {JobId} ({JobType}, Status: {Status}, LocalWorkerSignalled: {Signalled})",
            updated.Id, updated.JobType, updated.Status, signalledLocal);

        return updated.ToDto();
    }

    public IReadOnlyList<JobTypeInfoDto> GetRegisteredJobTypes() =>
        _handlerRegistry.GetRegisteredJobTypes();

    private static string NormalizePayloadJson(JsonElement? payload)
    {
        if (!payload.HasValue ||
            payload.Value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
        {
            return "{}";
        }

        if (payload.Value.ValueKind == JsonValueKind.String)
        {
            var rawString = payload.Value.GetString();
            if (string.IsNullOrWhiteSpace(rawString))
                return "{}";

            try
            {
                using var doc = JsonDocument.Parse(rawString);
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                    throw new BadRequestException("Job payload JSON string must represent a JSON object.");

                return doc.RootElement.GetRawText();
            }
            catch (JsonException ex)
            {
                throw new BadRequestException($"Invalid JSON payload: {ex.Message}");
            }
        }

        if (payload.Value.ValueKind != JsonValueKind.Object)
        {
            throw new BadRequestException("Job payload must be a JSON object.");
        }

        return payload.Value.GetRawText();
    }
}
