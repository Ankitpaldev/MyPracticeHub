using MyPracticeHub.Models.Entities;

namespace MyPracticeHub.Repositories.Interfaces;

public interface ICategoryRepository : IRepository<ProjectCategory>
{
    Task<IReadOnlyList<ProjectCategory>> GetAllWithProjectsAsync(string? search = null, bool? isPredefined = null, CancellationToken cancellationToken = default);
    Task<ProjectCategory?> GetByIdWithProjectsAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameOrSlugAsync(string name, string slug, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<int> GetMaxDisplayOrderAsync(CancellationToken cancellationToken = default);
}
