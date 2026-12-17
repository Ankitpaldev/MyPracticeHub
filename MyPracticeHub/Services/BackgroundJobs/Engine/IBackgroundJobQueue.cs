using System.Threading.Channels;

namespace MyPracticeHub.Services.BackgroundJobs.Engine;

/// <summary>
/// In-memory notification channel used to wake background workers promptly.
/// Persistence and recovery are backed by SQL Server, never exclusively by this channel.
/// </summary>
public interface IBackgroundJobQueue
{
    ChannelReader<int> Reader { get; }

    ValueTask<bool> EnqueueAsync(int jobId, CancellationToken cancellationToken = default);
}
