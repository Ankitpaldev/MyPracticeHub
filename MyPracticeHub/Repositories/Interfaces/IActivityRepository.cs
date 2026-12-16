using MyPracticeHub.Models.Entities;

namespace MyPracticeHub.Repositories.Interfaces;

public interface IActivityRepository : IRepository<ProjectActivity>
{
    Task<IReadOnlyList<ProjectActivity>> GetRecentAsync(string? userId, bool includeAllUsers, int take = 12, CancellationToken cancellationToken = default);
}
