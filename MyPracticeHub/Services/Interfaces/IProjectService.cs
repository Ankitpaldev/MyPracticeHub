using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Projects;

namespace MyPracticeHub.Services.Interfaces;

public interface IProjectService
{
    Task<PagedResult<ProjectListItemDto>> GetPagedAsync(string userId, bool isAdmin, ProjectFilterQueryDto filter, CancellationToken cancellationToken = default);
    Task<ProjectDetailDto> GetByIdAsync(int id, string userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<ProjectDetailDto> CreateAsync(CreateProjectDto dto, string userId, CancellationToken cancellationToken = default);
    Task<ProjectDetailDto> UpdateAsync(int id, UpdateProjectDto dto, string userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<ProjectDetailDto> UpdateStatusAsync(int id, UpdateProjectStatusDto dto, string userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, string userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<ProjectTechnologyDto> AddTechnologyAsync(int projectId, AddTechnologyDto dto, string userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task RemoveTechnologyAsync(int projectId, int technologyId, string userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<ProjectNoteDto> AddNoteAsync(int projectId, CreateProjectNoteDto dto, string userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task RemoveNoteAsync(int projectId, int noteId, string userId, bool isAdmin, CancellationToken cancellationToken = default);
}
