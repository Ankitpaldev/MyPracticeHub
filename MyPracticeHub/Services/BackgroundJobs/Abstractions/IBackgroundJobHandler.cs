namespace MyPracticeHub.Services.BackgroundJobs.Abstractions;

/// <summary>
/// Non-generic contract for background job handlers resolved per execution scope.
/// Implementations should be idempotent to support at-least-once delivery semantics.
/// </summary>
public interface IBackgroundJobHandler
{
    string JobType { get; }
    string DisplayName { get; }
    string Description { get; }
    string SamplePayload { get; }

    Task ExecuteAsync(BackgroundJobContext context, CancellationToken cancellationToken);
}
