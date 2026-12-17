using MyPracticeHub.Models.DTOs.Jobs;

namespace MyPracticeHub.Services.BackgroundJobs.Abstractions;


public interface IBackgroundJobHandlerRegistry
{
    bool TryGetCanonicalJobType(string jobType, out string canonicalJobType);
    IBackgroundJobHandler ResolveHandler(IServiceProvider scopedProvider, string jobType);
    IReadOnlyList<JobTypeInfoDto> GetRegisteredJobTypes();
}
