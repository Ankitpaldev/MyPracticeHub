using MyPracticeHub.Helpers;
using MyPracticeHub.Models.Enums;

namespace MyPracticeHub.Models.DTOs.Projects;

public sealed class ProjectFilterQueryDto
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public DifficultyLevel? Difficulty { get; set; }
    public ProjectStatus? Status { get; set; }
    public string? Technology { get; set; }
    public string SortBy { get; set; } = "UpdatedAt";
    public string SortDirection { get; set; } = "desc";
    public int PageNumber { get; set; } = AppConstants.Pagination.DefaultPageNumber;
    public int PageSize { get; set; } = AppConstants.Pagination.DefaultPageSize;
}

public sealed class ProjectListItemDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string CategoryColor { get; set; } = "#4f46e5";
    public string CategoryIcon { get; set; } = "bi-folder2-open";
    public DifficultyLevel DifficultyLevel { get; set; }
    public ProjectStatus Status { get; set; }
    public int ProgressPercentage { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public IReadOnlyList<string> Technologies { get; set; } = Array.Empty<string>();
    public int NotesCount { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class ProjectDetailDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string CategoryColor { get; set; } = "#4f46e5";
    public string CategoryIcon { get; set; } = "bi-folder2-open";
    public DifficultyLevel DifficultyLevel { get; set; }
    public ProjectStatus Status { get; set; }
    public int ProgressPercentage { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? LearningNotes { get; set; }
    public string? RepositoryUrl { get; set; }
    public string? DemoUrl { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public IReadOnlyList<ProjectTechnologyDto> Technologies { get; set; } = Array.Empty<ProjectTechnologyDto>();
    public IReadOnlyList<ProjectNoteDto> Notes { get; set; } = Array.Empty<ProjectNoteDto>();
}

public sealed class CreateProjectDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public DifficultyLevel DifficultyLevel { get; set; } = DifficultyLevel.Intermediate;
    public ProjectStatus Status { get; set; } = ProjectStatus.NotStarted;
    public int ProgressPercentage { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? LearningNotes { get; set; }
    public string? RepositoryUrl { get; set; }
    public string? DemoUrl { get; set; }
    public List<AddTechnologyDto> Technologies { get; set; } = new();
}

public sealed class UpdateProjectDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public DifficultyLevel DifficultyLevel { get; set; }
    public ProjectStatus Status { get; set; }
    public int ProgressPercentage { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? LearningNotes { get; set; }
    public string? RepositoryUrl { get; set; }
    public string? DemoUrl { get; set; }
    public List<AddTechnologyDto>? Technologies { get; set; }
}

public sealed class UpdateProjectStatusDto
{
    public ProjectStatus Status { get; set; }
    public int? ProgressPercentage { get; set; }
}

public sealed class ProjectTechnologyDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Version { get; set; }
    public string? CategoryTag { get; set; }
}

public sealed class AddTechnologyDto
{
    public string Name { get; set; } = string.Empty;
    public string? Version { get; set; }
    public string? CategoryTag { get; set; }
}

public sealed class ProjectNoteDto
{
    public int Id { get; set; }
    public int PracticeProjectId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public NoteType NoteType { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class CreateProjectNoteDto
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public NoteType NoteType { get; set; } = NoteType.General;
}
