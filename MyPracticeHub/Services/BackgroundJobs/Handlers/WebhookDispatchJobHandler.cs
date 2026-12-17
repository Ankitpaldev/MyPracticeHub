using MyPracticeHub.Services.BackgroundJobs.Abstractions;

namespace MyPracticeHub.Services.BackgroundJobs.Handlers;

public sealed class WebhookDispatchPayload
{
    public string Endpoint { get; set; } = "https://hooks.practicehub.dev/events";
    public string EventName { get; set; } = "practice.event";
    public int Steps { get; set; } = 3;
    public int StepDelayMs { get; set; } = 250;
    public bool FailAlways { get; set; }
}

/// <summary>
/// Simulates multi-step outbound webhook delivery with cooperative cancellation checkpoints.
/// </summary>
public sealed class WebhookDispatchJobHandler : BackgroundJobHandlerBase<WebhookDispatchPayload>
{
    private readonly ILogger<WebhookDispatchJobHandler> _logger;

    public WebhookDispatchJobHandler(ILogger<WebhookDispatchJobHandler> logger)
    {
        _logger = logger;
    }

    public override string JobType => "WebhookDispatch";
    public override string DisplayName => "Webhook Dispatch";
    public override string Description => "Executes chunked outbound webhook steps with CancellationToken checkpoints for cancellation and shutdown verification.";
    public override string SamplePayload => """{"endpoint":"https://hooks.practicehub.dev/events","eventName":"project.completed","steps":5,"stepDelayMs":500,"failAlways":false}""";

    protected override async Task ExecuteAsync(
        WebhookDispatchPayload payload,
        BackgroundJobContext context,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(payload.Endpoint))
            throw new InvalidOperationException("Webhook endpoint is required.");

        var steps = Math.Clamp(payload.Steps, 1, 100);
        var delayMs = Math.Clamp(payload.StepDelayMs, 0, 10_000);

        for (var step = 1; step <= steps; step++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (delayMs > 0)
                await Task.Delay(delayMs, cancellationToken);

            _logger.LogDebug(
                "WebhookDispatch step {Step}/{TotalSteps} for {EventName} -> {Endpoint} (JobId: {JobId})",
                step, steps, payload.EventName, payload.Endpoint, context.JobId);
        }

        if (payload.FailAlways)
        {
            throw new InvalidOperationException(
                $"Webhook endpoint '{payload.Endpoint}' returned simulated HTTP 503 Service Unavailable.");
        }

        _logger.LogInformation(
            "Webhook dispatched to {Endpoint} for event {EventName} (JobId: {JobId}, CorrelationId: {CorrelationId})",
            payload.Endpoint, payload.EventName, context.JobId, context.CorrelationId);
    }
}
