using MyPracticeHub.Models.DTOs.Jobs;

namespace MyPracticeHub.Services.BackgroundJobs.Abstractions;

public sealed class BackgroundJobHandlerRegistry : IBackgroundJobHandlerRegistry
{
    private readonly Dictionary<string, JobTypeDescriptor> _descriptors;

    public BackgroundJobHandlerRegistry(IServiceScopeFactory scopeFactory)
    {
        _descriptors = new Dictionary<string, JobTypeDescriptor>(StringComparer.OrdinalIgnoreCase);

        using var scope = scopeFactory.CreateScope();
        var handlers = scope.ServiceProvider.GetServices<IBackgroundJobHandler>();

        foreach (var handler in handlers)
        {
            if (string.IsNullOrWhiteSpace(handler.JobType))
                throw new InvalidOperationException($"Handler '{handler.GetType().Name}' must declare a non-empty JobType.");

            if (_descriptors.ContainsKey(handler.JobType))
                throw new InvalidOperationException($"Duplicate background job handler registered for JobType '{handler.JobType}'.");

            _descriptors[handler.JobType] = new JobTypeDescriptor(
                handler.GetType(),
                new JobTypeInfoDto
                {
                    JobType = handler.JobType,
                    DisplayName = handler.DisplayName,
                    Description = handler.Description,
                    SamplePayload = handler.SamplePayload
                });
        }
    }

    public bool TryGetCanonicalJobType(string jobType, out string canonicalJobType)
    {
        if (!string.IsNullOrWhiteSpace(jobType) &&
            _descriptors.TryGetValue(jobType.Trim(), out var descriptor))
        {
            canonicalJobType = descriptor.Info.JobType;
            return true;
        }

        canonicalJobType = string.Empty;
        return false;
    }

    public IBackgroundJobHandler ResolveHandler(IServiceProvider scopedProvider, string jobType)
    {
        if (!_descriptors.TryGetValue(jobType, out var descriptor))
            throw new InvalidOperationException($"No background job handler is registered for JobType '{jobType}'.");

        var scopedHandlers = scopedProvider.GetServices<IBackgroundJobHandler>();
        return scopedHandlers.FirstOrDefault(h => h.GetType() == descriptor.HandlerType)
            ?? throw new InvalidOperationException($"Failed to resolve handler '{descriptor.HandlerType.Name}' from DI scope.");
    }

    public IReadOnlyList<JobTypeInfoDto> GetRegisteredJobTypes() =>
        _descriptors.Values
            .Select(d => d.Info)
            .OrderBy(i => i.JobType, StringComparer.OrdinalIgnoreCase)
            .ToList();

    private sealed record JobTypeDescriptor(Type HandlerType, JobTypeInfoDto Info);
}
