using MyPracticeHub.Mapping;
using MyPracticeHub.Models.DTOs.Dashboard;
using MyPracticeHub.Models.Enums;
using MyPracticeHub.Repositories.Interfaces;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Services.Implementations;

public sealed class DashboardService : IDashboardService
{
    private readonly IProjectRepository _projectRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IActivityRepository _activityRepository;

    public DashboardService(
        IProjectRepository projectRepository,
        ICategoryRepository categoryRepository,
        IActivityRepository activityRepository)
    {
        _projectRepository = projectRepository;
        _categoryRepository = categoryRepository;
        _activityRepository = activityRepository;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var projects = await _projectRepository.GetUserProjectsWithCategoryAsync(userId, isAdmin, cancellationToken);
        var categories = await _categoryRepository.GetAllWithProjectsAsync(cancellationToken: cancellationToken);
        var activities = await _activityRepository.GetRecentAsync(userId, isAdmin, 10, cancellationToken);

        var total = projects.Count;
        var completed = projects.Count(p => p.Status == ProjectStatus.Completed);
        var inProgress = projects.Count(p => p.Status == ProjectStatus.InProgress);
        var notStarted = projects.Count(p => p.Status == ProjectStatus.NotStarted);

        var overallProgress = total == 0
            ? 0
            : Math.Round(projects.Average(p => p.ProgressPercentage), 1);

        var completionRate = total == 0
            ? 0
            : Math.Round(completed * 100.0 / total, 1);

        var projectsByCategory = projects
            .GroupBy(p => p.CategoryId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var categoryBreakdown = categories.Select(c =>
        {
            var catProjects = projectsByCategory.TryGetValue(c.Id, out var list)
                ? list
                : new List<Models.Entities.PracticeProject>();

            return new CategoryProgressDto
            {
                CategoryId = c.Id,
                CategoryName = c.Name,
                IconClass = c.IconClass,
                ColorHex = c.ColorHex,
                IsPredefined = c.IsPredefined,
                TotalProjects = catProjects.Count,
                CompletedProjects = catProjects.Count(p => p.Status == ProjectStatus.Completed),
                AverageProgress = catProjects.Count == 0
                    ? 0
                    : Math.Round(catProjects.Average(p => p.ProgressPercentage), 1)
            };
        }).ToList();

        var difficultyBreakdown = Enum.GetValues<DifficultyLevel>()
            .Select(level => new DifficultyStatsDto
            {
                Difficulty = level,
                Label = level.ToString(),
                Count = projects.Count(p => p.DifficultyLevel == level)
            })
            .ToList();

        var recentActivities = activities.Select(a => new RecentActivityDto
        {
            Id = a.Id,
            PracticeProjectId = a.PracticeProjectId,
            ActionType = a.ActionType,
            Title = a.Title,
            Description = a.Description,
            UserName = a.User?.FullName ?? "Developer",
            CreatedAt = a.CreatedAt
        }).ToList();

        var recentProjects = projects
            .Take(6)
            .Select(p => p.ToListItemDto())
            .ToList();

        return new DashboardSummaryDto
        {
            TotalProjects = total,
            CompletedProjects = completed,
            InProgressProjects = inProgress,
            NotStartedProjects = notStarted,
            TotalCategories = categories.Count,
            OverallLearningProgress = overallProgress,
            CompletionRate = completionRate,
            CategoryBreakdown = categoryBreakdown,
            DifficultyBreakdown = difficultyBreakdown,
            RecentActivities = recentActivities,
            RecentProjects = recentProjects
        };
    }
}
