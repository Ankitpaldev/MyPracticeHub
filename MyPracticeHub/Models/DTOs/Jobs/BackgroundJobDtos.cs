using System.Text.Json;
using MyPracticeHub.Helpers;
using MyPracticeHub.Models.Enums;

namespace MyPracticeHub.Models.DTOs.Jobs;

public sealed class SubmitJobDto
{
    public string JobType { get; set; } = string.Empty;
    public JsonElement? Payload { get; set; }
    public int Priority { get; set; }
    public int? MaxRetries { get; set; }
    public string? CorrelationId { get; set; }
    public string? IdempotencyKey { get; set; }
}

public sealed class JobFilterQueryDto
{
    public string? Search { get; set; }
    public string? JobType { get; set; }
    public JobStatus? Status { get; set; }
    public string SortBy { get; set; } = "CreatedAt";
    public string SortDirection { get; set; } = "desc";
    public int PageNumber { get; set; } = AppConstants.Pagination.DefaultPageNumber;
    public int PageSize { get; set; } = AppConstants.Pagination.DefaultPageSize;
}

public sealed class BackgroundJobDto
{
    public int Id { get; set; }
    public string JobType { get; set; } = string.Empty;
    public string Payload { get; set; } = "{}";
    public JobStatus Status { get; set; }
    public string StatusLabel => Status.ToString();
    public int Priority { get; set; }
    public int RetryCount { get; set; }
    public int MaxRetries { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? NextRetryAt { get; set; }
    public string? LastError { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public string? IdempotencyKey { get; set; }
    public string? LockedBy { get; set; }
    public DateTime? LockedUntil { get; set; }
    public bool CancellationRequested { get; set; }
    public string? CreatedByUserId { get; set; }
}

public sealed class JobSummaryDto
{
    public int TotalCount { get; set; }
    public int PendingCount { get; set; }
    public int ProcessingCount { get; set; }
    public int CompletedCount { get; set; }
    public int FailedCount { get; set; }
    public int CancelledCount { get; set; }
    public IReadOnlyList<string> JobTypes { get; set; } = Array.Empty<string>();
}

public sealed class JobTypeInfoDto
{
    public string JobType { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string SamplePayload { get; set; } = "{}";
}
