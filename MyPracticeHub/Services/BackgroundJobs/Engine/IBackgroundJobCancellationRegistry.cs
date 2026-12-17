namespace MyPracticeHub.Services.BackgroundJobs.Engine;

/// <summary>
/// Tracks active job CancellationTokenSources on the current application instance
/// to deliver immediate cooperative cancellation signals.
/// </summary>
public interface IBackgroundJobCancellationRegistry
{
    CancellationTokenSource Register(int jobId, CancellationToken hostStoppingToken);
    void Unregister(int jobId, CancellationTokenSource cts);
    bool TryCancel(int jobId);
    bool IsRunning(int jobId);
}
