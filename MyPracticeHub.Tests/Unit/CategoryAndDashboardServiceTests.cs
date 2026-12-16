using MyPracticeHub.Helpers;
using MyPracticeHub.Models.DTOs.Categories;
using MyPracticeHub.Models.DTOs.Projects;
using MyPracticeHub.Models.Enums;
using MyPracticeHub.Repositories.Implementations;
using MyPracticeHub.Services.Implementations;
using MyPracticeHub.Tests.Helpers;

namespace MyPracticeHub.Tests.Unit;

public sealed class CategoryAndDashboardServiceTests
{
    [Fact]
    public async Task CategoryService_PreventsDeletingPredefinedAndNonEmptyCategories()
    {
        await using var context = TestDbContextFactory.CreateInMemoryContext();
        var (user1, _, predefined, custom) = await TestDbContextFactory.SeedBasicDataAsync(context);

        var categoryService = new CategoryService(new CategoryRepository(context), new ActivityRepository(context));
        var projectService = new ProjectService(new ProjectRepository(context), new CategoryRepository(context), new ActivityRepository(context));

        // Predefined cannot be deleted even by Admin
        await Assert.ThrowsAsync<ForbiddenException>(() => categoryService.DeleteAsync(predefined.Id, user1.Id, isAdmin: true));

        // Duplicate name rejected
        await Assert.ThrowsAsync<ConflictException>(() => categoryService.CreateAsync(new CreateCategoryDto
        {
            Name = predefined.Name
        }, user1.Id));

        // Non-empty custom category cannot be deleted
        await projectService.CreateAsync(new CreateProjectDto
        {
            Name = "Attached Project",
            Description = "Attached to custom category.",
            CategoryId = custom.Id
        }, user1.Id);

        await Assert.ThrowsAsync<ConflictException>(() => categoryService.DeleteAsync(custom.Id, user1.Id, isAdmin: false));
    }

    [Fact]
    public async Task DashboardService_ComputesAccurateTotalsAndRates()
    {
        await using var context = TestDbContextFactory.CreateInMemoryContext();
        var (user1, _, cat1, _) = await TestDbContextFactory.SeedBasicDataAsync(context);

        var projectService = new ProjectService(new ProjectRepository(context), new CategoryRepository(context), new ActivityRepository(context));
        var dashboardService = new DashboardService(new ProjectRepository(context), new CategoryRepository(context), new ActivityRepository(context));

        await projectService.CreateAsync(new CreateProjectDto
        {
            Name = "Completed Build",
            Description = "Completed project for KPI test.",
            CategoryId = cat1.Id,
            Status = ProjectStatus.Completed,
            ProgressPercentage = 100
        }, user1.Id);

        await projectService.CreateAsync(new CreateProjectDto
        {
            Name = "In Progress Build",
            Description = "Active project for KPI test.",
            CategoryId = cat1.Id,
            Status = ProjectStatus.InProgress,
            ProgressPercentage = 50
        }, user1.Id);

        var summary = await dashboardService.GetSummaryAsync(user1.Id, isAdmin: false);

        Assert.Equal(2, summary.TotalProjects);
        Assert.Equal(1, summary.CompletedProjects);
        Assert.Equal(1, summary.PendingProjects);
        Assert.Equal(50.0, summary.CompletionRate);
        Assert.Equal(75.0, summary.OverallLearningProgress);
    }
}
