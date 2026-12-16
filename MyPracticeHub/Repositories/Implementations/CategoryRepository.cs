using Microsoft.EntityFrameworkCore;
using MyPracticeHub.Data;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Repositories.Interfaces;

namespace MyPracticeHub.Repositories.Implementations;

public sealed class CategoryRepository : Repository<ProjectCategory>, ICategoryRepository
{
    public CategoryRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<ProjectCategory>> GetAllWithProjectsAsync(
        string? search = null,
        bool? isPredefined = null,
        CancellationToken cancellationToken = default)
    {
        var query = Context.ProjectCategories
            .AsNoTracking()
            .Include(c => c.Projects)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c => c.Name.Contains(term) || (c.Description != null && c.Description.Contains(term)));
        }

        if (isPredefined.HasValue)
        {
            query = query.Where(c => c.IsPredefined == isPredefined.Value);
        }

        return await query
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<ProjectCategory?> GetByIdWithProjectsAsync(int id, CancellationToken cancellationToken = default) =>
        await Context.ProjectCategories
            .Include(c => c.Projects)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<bool> ExistsByNameOrSlugAsync(string name, string slug, int? excludeId = null, CancellationToken cancellationToken = default)
    {
        var query = Context.ProjectCategories.AsNoTracking();
        if (excludeId.HasValue)
        {
            query = query.Where(c => c.Id != excludeId.Value);
        }

        return await query.AnyAsync(c => c.Name == name || c.Slug == slug, cancellationToken);
    }

    public async Task<int> GetMaxDisplayOrderAsync(CancellationToken cancellationToken = default)
    {
        if (!await Context.ProjectCategories.AnyAsync(cancellationToken))
            return 0;

        return await Context.ProjectCategories.MaxAsync(c => c.DisplayOrder, cancellationToken);
    }
}
