using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Projects;
using MyPracticeHub.Models.Entities;

namespace MyPracticeHub.Repositories.Interfaces;

public interface IProjectRepository : IRepository<PracticeProject>
{
    Task<PagedResult<PracticeProject>> GetPagedAsync(
        string? userId,
        bool includeAllUsers,
        ProjectFilterQueryDto filter,
        CancellationToken cancellationToken = default);

    Task<PracticeProject?> GetDetailedByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PracticeProject>> GetUserProjectsWithCategoryAsync(string? userId, bool includeAllUsers, CancellationToken cancellationToken = default);
    Task<ProjectTechnology?> GetTechnologyByIdAsync(int projectId, int technologyId, CancellationToken cancellationToken = default);
    Task<ProjectNote?> GetNoteByIdAsync(int projectId, int noteId, CancellationToken cancellationToken = default);
}
