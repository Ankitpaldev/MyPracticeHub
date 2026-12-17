using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Jobs;

namespace MyPracticeHub.Services.Interfaces;

public interface IBackgroundJobService
{
    Task<(BackgroundJobDto Job, bool Created)> SubmitJobAsync(SubmitJobDto dto,string? userId,CancellationToken cancellationToken = default);
    Task<PagedResult<BackgroundJobDto>> GetPagedAsync(JobFilterQueryDto filter,CancellationToken cancellationToken = default);
    Task<BackgroundJobDto> GetByIdAsync(int id,CancellationToken cancellationToken = default);
    Task<JobSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);

    Task<BackgroundJobDto> RetryJobAsync(int id,CancellationToken cancellationToken = default);
    Task<BackgroundJobDto> CancelJobAsync(int id,CancellationToken cancellationToken = default);
    IReadOnlyList<JobTypeInfoDto> GetRegisteredJobTypes();
}
