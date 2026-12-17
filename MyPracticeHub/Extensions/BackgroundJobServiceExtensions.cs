using MyPracticeHub.Helpers;
using MyPracticeHub.Repositories.Implementations;
using MyPracticeHub.Repositories.Interfaces;
using MyPracticeHub.Services.BackgroundJobs.Abstractions;
using MyPracticeHub.Services.BackgroundJobs.Engine;
using MyPracticeHub.Services.BackgroundJobs.Handlers;
using MyPracticeHub.Services.Implementations;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Extensions;

public static class BackgroundJobServiceExtensions
{
    /// <summary>
    /// Registers the background job persistence repository, channel queue,
    /// job handlers, processing worker service, and application service.
    /// </summary>
    public static IServiceCollection AddBackgroundJobServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var section = configuration.GetSection(BackgroundJobOptions.SectionName);
        services.Configure<BackgroundJobOptions>(section);

        var options = section.Get<BackgroundJobOptions>() ?? new BackgroundJobOptions();
        services.Configure<HostOptions>(hostOptions =>
        {
            hostOptions.ShutdownTimeout = TimeSpan.FromSeconds(Math.Max(5, options.ShutdownTimeoutSeconds));
        });

        services.AddScoped<IBackgroundJobRepository, BackgroundJobRepository>();
        services.AddScoped<IBackgroundJobService, BackgroundJobService>();

        services.AddSingleton<IBackgroundJobQueue, ChannelBackgroundJobQueue>();
        services.AddSingleton<IBackgroundJobCancellationRegistry, BackgroundJobCancellationRegistry>();
        services.AddSingleton<IBackgroundJobHandlerRegistry, BackgroundJobHandlerRegistry>();

        // Scoped job handlers (each job execution gets an isolated DI scope)
        services.AddScoped<IBackgroundJobHandler, EmailNotificationJobHandler>();
        services.AddScoped<IBackgroundJobHandler, ReportGenerationJobHandler>();
        services.AddScoped<IBackgroundJobHandler, DataCleanupJobHandler>();
        services.AddScoped<IBackgroundJobHandler, WebhookDispatchJobHandler>();

        services.AddHostedService<BackgroundJobProcessorService>();

        return services;
    }
}
