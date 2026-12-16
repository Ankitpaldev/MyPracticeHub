using Microsoft.EntityFrameworkCore;
using MyPracticeHub.Data;
using MyPracticeHub.Helpers;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Projects;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Repositories.Interfaces;

namespace MyPracticeHub.Repositories.Implementations;

public sealed class ProjectRepository : Repository<PracticeProject>, IProjectRepository
{
    public ProjectRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<PagedResult<PracticeProject>> GetPagedAsync(
        string? userId,
        bool includeAllUsers,
        ProjectFilterQueryDto filter,
        CancellationToken cancellationToken = default)
    {
        var query = Context.PracticeProjects
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.Category)
            .Include(p => p.User)
            .Include(p => p.Technologies)
            .Include(p => p.Notes)
            .AsQueryable();

        if (!includeAllUsers && !string.IsNullOrEmpty(userId))
        {
            query = query.Where(p => p.UserId == userId);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(p =>
                p.Name.Contains(term) ||
                p.Description.Contains(term) ||
                p.Category.Name.Contains(term) ||
                p.Technologies.Any(t => t.Name.Contains(term)));
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == filter.CategoryId.Value);
        }

        if (filter.Difficulty.HasValue)
        {
            query = query.Where(p => p.DifficultyLevel == filter.Difficulty.Value);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(p => p.Status == filter.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Technology))
        {
            var tech = filter.Technology.Trim();
            query = query.Where(p => p.Technologies.Any(t => t.Name.Contains(tech)));
        }

        query = ApplySorting(query, filter.SortBy, filter.SortDirection);

        var pageNumber = Math.Max(1, filter.PageNumber);
        var pageSize = Math.Clamp(filter.PageSize, 1, AppConstants.Pagination.MaxPageSize);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PracticeProject>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<PracticeProject?> GetDetailedByIdAsync(int id, CancellationToken cancellationToken = default) =>
        await Context.PracticeProjects
            .AsSplitQuery()
            .Include(p => p.Category)
            .Include(p => p.User)
            .Include(p => p.Technologies)
            .Include(p => p.Notes)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PracticeProject>> GetUserProjectsWithCategoryAsync(
        string? userId,
        bool includeAllUsers,
        CancellationToken cancellationToken = default)
    {
        var query = Context.PracticeProjects
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.Category)
            .Include(p => p.User)
            .Include(p => p.Technologies)
            .Include(p => p.Notes)
            .AsQueryable();

        if (!includeAllUsers && !string.IsNullOrEmpty(userId))
        {
            query = query.Where(p => p.UserId == userId);
        }

        return await query
            .OrderByDescending(p => p.UpdatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<ProjectTechnology?> GetTechnologyByIdAsync(int projectId, int technologyId, CancellationToken cancellationToken = default) =>
        await Context.ProjectTechnologies
            .FirstOrDefaultAsync(t => t.PracticeProjectId == projectId && t.Id == technologyId, cancellationToken);

    public async Task<ProjectNote?> GetNoteByIdAsync(int projectId, int noteId, CancellationToken cancellationToken = default) =>
        await Context.ProjectNotes
            .FirstOrDefaultAsync(n => n.PracticeProjectId == projectId && n.Id == noteId, cancellationToken);

    private static IQueryable<PracticeProject> ApplySorting(IQueryable<PracticeProject> query, string sortBy, string sortDirection)
    {
        var isAsc = string.Equals(sortDirection, "asc", StringComparison.OrdinalIgnoreCase);

        return sortBy.ToLowerInvariant() switch
        {
            "name" => isAsc ? query.OrderBy(p => p.Name) : query.OrderByDescending(p => p.Name),
            "difficulty" or "difficultylevel" => isAsc ? query.OrderBy(p => p.DifficultyLevel) : query.OrderByDescending(p => p.DifficultyLevel),
            "status" => isAsc ? query.OrderBy(p => p.Status) : query.OrderByDescending(p => p.Status),
            "progress" or "progresspercentage" => isAsc ? query.OrderBy(p => p.ProgressPercentage) : query.OrderByDescending(p => p.ProgressPercentage),
            "createdat" => isAsc ? query.OrderBy(p => p.CreatedAt) : query.OrderByDescending(p => p.CreatedAt),
            "startdate" => isAsc ? query.OrderBy(p => p.StartDate) : query.OrderByDescending(p => p.StartDate),
            _ => isAsc ? query.OrderBy(p => p.UpdatedAt) : query.OrderByDescending(p => p.UpdatedAt)
        };
    }
}
