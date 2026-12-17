using System.Collections.Concurrent;

namespace MyPracticeHub.Services.BackgroundJobs.Engine;

public sealed class BackgroundJobCancellationRegistry : IBackgroundJobCancellationRegistry
{
    private readonly ConcurrentDictionary<int, CancellationTokenSource> _activeJobs = new();

    public CancellationTokenSource Register(int jobId, CancellationToken hostStoppingToken)
    {
        var cts = CancellationTokenSource.CreateLinkedTokenSource(hostStoppingToken);
        _activeJobs[jobId] = cts;
        return cts;
    }

    public void Unregister(int jobId, CancellationTokenSource cts)
    {
        _activeJobs.TryRemove(new KeyValuePair<int, CancellationTokenSource>(jobId, cts));
        cts.Dispose();
    }

    public bool TryCancel(int jobId)
    {
        if (!_activeJobs.TryGetValue(jobId, out var cts))
            return false;

        try
        {
            cts.Cancel();
            return true;
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
    }

    public bool IsRunning(int jobId) => _activeJobs.ContainsKey(jobId);
}
