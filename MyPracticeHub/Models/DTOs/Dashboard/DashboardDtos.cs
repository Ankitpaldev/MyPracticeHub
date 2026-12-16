using MyPracticeHub.Models.DTOs.Projects;
using MyPracticeHub.Models.Enums;

namespace MyPracticeHub.Models.DTOs.Dashboard;

public sealed class DashboardSummaryDto
{
    public int TotalProjects { get; set; }
    public int CompletedProjects { get; set; }
    public int InProgressProjects { get; set; }
    public int NotStartedProjects { get; set; }
    public int PendingProjects => InProgressProjects + NotStartedProjects;
    public int TotalCategories { get; set; }
    public double OverallLearningProgress { get; set; }
    public double CompletionRate { get; set; }
    public IReadOnlyList<CategoryProgressDto> CategoryBreakdown { get; set; } = Array.Empty<CategoryProgressDto>();
    public IReadOnlyList<DifficultyStatsDto> DifficultyBreakdown { get; set; } = Array.Empty<DifficultyStatsDto>();
    public IReadOnlyList<RecentActivityDto> RecentActivities { get; set; } = Array.Empty<RecentActivityDto>();
    public IReadOnlyList<ProjectListItemDto> RecentProjects { get; set; } = Array.Empty<ProjectListItemDto>();
}

public sealed class CategoryProgressDto
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string IconClass { get; set; } = "bi-folder2-open";
    public string ColorHex { get; set; } = "#4f46e5";
    public bool IsPredefined { get; set; }
    public int TotalProjects { get; set; }
    public int CompletedProjects { get; set; }
    public double AverageProgress { get; set; }
}

public sealed class DifficultyStatsDto
{
    public DifficultyLevel Difficulty { get; set; }
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
}

public sealed class RecentActivityDto
{
    public int Id { get; set; }
    public int? PracticeProjectId { get; set; }
    public ActivityType ActionType { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string UserName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
