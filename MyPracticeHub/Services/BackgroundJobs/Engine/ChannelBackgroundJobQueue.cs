using System.Threading.Channels;
using Microsoft.Extensions.Options;
using MyPracticeHub.Helpers;

namespace MyPracticeHub.Services.BackgroundJobs.Engine;

public sealed class ChannelBackgroundJobQueue : IBackgroundJobQueue
{
    private readonly Channel<int> _channel;

    public ChannelBackgroundJobQueue(IOptions<BackgroundJobOptions> options)
    {
        var capacity = Math.Max(16, options.Value.ChannelCapacity);
        _channel = Channel.CreateBounded<int>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = false,
            SingleWriter = false
        });
    }

    public ChannelReader<int> Reader => _channel.Reader;

    public async ValueTask<bool> EnqueueAsync(int jobId, CancellationToken cancellationToken = default)
    {
        if (_channel.Writer.TryWrite(jobId))
            return true;

        try
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromMilliseconds(250));
            await _channel.Writer.WriteAsync(jobId, timeoutCts.Token);
            return true;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Bounded channel is saturated; the persisted job will still be picked up by the recovery sweeper.
            return false;
        }
        catch (ChannelClosedException)
        {
            return false;
        }
    }
}
