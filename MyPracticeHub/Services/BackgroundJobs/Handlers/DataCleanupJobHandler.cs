using Microsoft.EntityFrameworkCore;
using MyPracticeHub.Data;
using MyPracticeHub.Models.Enums;
using MyPracticeHub.Services.BackgroundJobs.Abstractions;

namespace MyPracticeHub.Services.BackgroundJobs.Handlers;

public sealed class DataCleanupPayload
{
    public int OlderThanDays { get; set; } = 30;
    public bool DryRun { get; set; } = true;
    public int SimulateDelayMs { get; set; } = 300;
}

/// <summary>
/// Safely purges or audits expired completed/cancelled job history idempotently.
/// </summary>
public sealed class DataCleanupJobHandler : BackgroundJobHandlerBase<DataCleanupPayload>
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ILogger<DataCleanupJobHandler> _logger;

    public DataCleanupJobHandler(
        ApplicationDbContext dbContext,
        ILogger<DataCleanupJobHandler> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public override string JobType => "DataCleanup";
    public override string DisplayName => "Data Cleanup";
    public override string Description => "Audits or purges expired completed/cancelled background job records older than the configured retention window.";
    public override string SamplePayload => """{"olderThanDays":30,"dryRun":true,"simulateDelayMs":400}""";

    protected override async Task ExecuteAsync(
        DataCleanupPayload payload,
        BackgroundJobContext context,
        CancellationToken cancellationToken)
    {
        var retentionDays = Math.Clamp(payload.OlderThanDays, 1, 3650);
        var cutoff = DateTime.UtcNow.AddDays(-retentionDays);

        if (payload.SimulateDelayMs > 0)
        {
            await Task.Delay(Math.Clamp(payload.SimulateDelayMs, 0, 30_000), cancellationToken);
        }

        var candidates = await _dbContext.BackgroundJobs
            .Where(j => j.Id != context.JobId
                        && (j.Status == JobStatus.Completed || j.Status == JobStatus.Cancelled)
                        && j.CompletedAt != null
                        && j.CompletedAt < cutoff)
            .ToListAsync(cancellationToken);

        if (!payload.DryRun && candidates.Count > 0)
        {
            _dbContext.BackgroundJobs.RemoveRange(candidates);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation(
            "DataCleanup finished (DryRun: {DryRun}, RetentionDays: {RetentionDays}, MatchedCount: {MatchedCount}, JobId: {JobId})",
            payload.DryRun, retentionDays, candidates.Count, context.JobId);
    }
}
