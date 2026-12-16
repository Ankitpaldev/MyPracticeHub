using Microsoft.EntityFrameworkCore;
using MyPracticeHub.Data;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Repositories.Interfaces;

namespace MyPracticeHub.Repositories.Implementations;

public sealed class ActivityRepository : Repository<ProjectActivity>, IActivityRepository
{
    public ActivityRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<ProjectActivity>> GetRecentAsync(
        string? userId,
        bool includeAllUsers,
        int take = 12,
        CancellationToken cancellationToken = default)
    {
        var query = Context.ProjectActivities
            .AsNoTracking()
            .Include(a => a.User)
            .AsQueryable();

        if (!includeAllUsers && !string.IsNullOrEmpty(userId))
        {
            query = query.Where(a => a.UserId == userId);
        }

        return await query
            .OrderByDescending(a => a.CreatedAt)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
