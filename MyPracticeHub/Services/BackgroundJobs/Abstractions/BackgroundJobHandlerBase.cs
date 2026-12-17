using System.Text.Json;

namespace MyPracticeHub.Services.BackgroundJobs.Abstractions;

/// <summary>
/// Strongly-typed base handler that deserializes JSON payloads consistently
/// and delegates execution to derived handlers.
/// </summary>
public abstract class BackgroundJobHandlerBase<TPayload> : IBackgroundJobHandler
    where TPayload : class, new()
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public abstract string JobType { get; }
    public abstract string DisplayName { get; }
    public abstract string Description { get; }
    public abstract string SamplePayload { get; }

    public async Task ExecuteAsync(BackgroundJobContext context, CancellationToken cancellationToken)
    {
        TPayload payload;
        try
        {
            var raw = string.IsNullOrWhiteSpace(context.RawPayload) ? "{}" : context.RawPayload;
            payload = JsonSerializer.Deserialize<TPayload>(raw, JsonOptions)
                ?? throw new InvalidOperationException($"Failed to deserialize payload for job type '{JobType}'.");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Invalid JSON payload for job type '{JobType}': {ex.Message}", ex);
        }

        await ExecuteAsync(payload, context, cancellationToken);
    }

    protected abstract Task ExecuteAsync(
        TPayload payload,
        BackgroundJobContext context,
        CancellationToken cancellationToken);
}
