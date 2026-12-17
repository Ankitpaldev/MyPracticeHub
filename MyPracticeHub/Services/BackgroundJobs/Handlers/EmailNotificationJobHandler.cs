using MyPracticeHub.Services.BackgroundJobs.Abstractions;

namespace MyPracticeHub.Services.BackgroundJobs.Handlers;

public sealed class EmailNotificationPayload
{
    public string To { get; set; } = "developer@practicehub.dev";
    public string Subject { get; set; } = "Notification";
    public string Body { get; set; } = string.Empty;
    public int SimulateDelayMs { get; set; } = 300;
    public int FailAttempts { get; set; }
}

/// <summary>
/// Dispatches email notifications idempotently using the job's CorrelationId/IdempotencyKey.
/// </summary>
public sealed class EmailNotificationJobHandler : BackgroundJobHandlerBase<EmailNotificationPayload>
{
    private readonly ILogger<EmailNotificationJobHandler> _logger;

    public EmailNotificationJobHandler(ILogger<EmailNotificationJobHandler> logger)
    {
        _logger = logger;
    }

    public override string JobType => "EmailNotification";
    public override string DisplayName => "Email Notification";
    public override string Description => "Sends a templated email notification with idempotent tracking and configurable retry testing.";
    public override string SamplePayload => """{"to":"developer@practicehub.dev","subject":"Weekly Practice Summary","body":"Your weekly ASP.NET Core progress digest is ready.","simulateDelayMs":400,"failAttempts":0}""";

    protected override async Task ExecuteAsync(
        EmailNotificationPayload payload,
        BackgroundJobContext context,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(payload.To))
            throw new InvalidOperationException("Email recipient ('to') is required.");

        if (payload.SimulateDelayMs > 0)
        {
            await Task.Delay(Math.Clamp(payload.SimulateDelayMs, 0, 30_000), cancellationToken);
        }

        if (payload.FailAttempts > 0 && context.RetryCount < payload.FailAttempts)
        {
            throw new InvalidOperationException(
                $"Simulated transient SMTP failure for '{payload.To}' on attempt {context.RetryCount + 1}.");
        }

        _logger.LogInformation(
            "Email notification dispatched to {Recipient} with Subject {Subject} (JobId: {JobId}, CorrelationId: {CorrelationId}, IdempotencyKey: {IdempotencyKey})",
            payload.To, payload.Subject, context.JobId, context.CorrelationId, context.IdempotencyKey);
    }
}
