using MyPracticeHub.Helpers;
using MyPracticeHub.Models.DTOs.Projects;
using MyPracticeHub.Models.Enums;
using MyPracticeHub.Repositories.Implementations;
using MyPracticeHub.Services.Implementations;
using MyPracticeHub.Tests.Helpers;

namespace MyPracticeHub.Tests.Unit;

public sealed class ProjectServiceTests
{
    [Fact]
    public async Task CreateAsync_CreatesProjectTechnologiesAndActivity()
    {
        await using var context = TestDbContextFactory.CreateInMemoryContext();
        var (user1, _, cat1, _) = await TestDbContextFactory.SeedBasicDataAsync(context);

        var service = new ProjectService(
            new ProjectRepository(context),
            new CategoryRepository(context),
            new ActivityRepository(context));

        var created = await service.CreateAsync(new CreateProjectDto
        {
            Name = "SignalR Live Feed",
            Description = "Real-time notifications hub using SignalR.",
            CategoryId = cat1.Id,
            DifficultyLevel = DifficultyLevel.Intermediate,
            Status = ProjectStatus.InProgress,
            ProgressPercentage = 35,
            Technologies = new List<AddTechnologyDto>
            {
                new() { Name = "SignalR" },
                new() { Name = "signalr" }, // duplicate should be deduplicated
                new() { Name = "EF Core" }
            }
        }, user1.Id);

        Assert.Equal("SignalR Live Feed", created.Name);
        Assert.Equal(2, created.Technologies.Count);
        Assert.Single(context.ProjectActivities);
    }

    [Fact]
    public async Task CreateAsync_ThrowsBadRequest_WhenEndDateBeforeStartDate()
    {
        await using var context = TestDbContextFactory.CreateInMemoryContext();
        var (user1, _, cat1, _) = await TestDbContextFactory.SeedBasicDataAsync(context);

        var service = new ProjectService(
            new ProjectRepository(context),
            new CategoryRepository(context),
            new ActivityRepository(context));

        await Assert.ThrowsAsync<BadRequestException>(() => service.CreateAsync(new CreateProjectDto
        {
            Name = "Invalid Dates Project",
            Description = "Should fail date validation in service layer.",
            CategoryId = cat1.Id,
            StartDate = new DateTime(2026, 6, 10),
            EndDate = new DateTime(2026, 6, 1)
        }, user1.Id));
    }

    [Fact]
    public async Task UpdateStatusAsync_ResetsProgressOnNotStarted_AndSets100OnCompleted()
    {
        await using var context = TestDbContextFactory.CreateInMemoryContext();
        var (user1, user2, cat1, _) = await TestDbContextFactory.SeedBasicDataAsync(context);

        var service = new ProjectService(
            new ProjectRepository(context),
            new CategoryRepository(context),
            new ActivityRepository(context));

        var project = await service.CreateAsync(new CreateProjectDto
        {
            Name = "Status Transitions Lab",
            Description = "Testing status normalization logic.",
            CategoryId = cat1.Id,
            Status = ProjectStatus.InProgress,
            ProgressPercentage = 60
        }, user1.Id);

        // Unauthorized non-admin user should get ForbiddenException
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.GetByIdAsync(project.Id, user2.Id, isAdmin: false));

        // Resetting to NotStarted without specifying progress resets to 0%
        var reset = await service.UpdateStatusAsync(project.Id, new UpdateProjectStatusDto
        {
            Status = ProjectStatus.NotStarted
        }, user1.Id, isAdmin: false);
        Assert.Equal(0, reset.ProgressPercentage);

        // Marking Completed forces 100%
        var completed = await service.UpdateStatusAsync(project.Id, new UpdateProjectStatusDto
        {
            Status = ProjectStatus.Completed,
            ProgressPercentage = 40
        }, user1.Id, isAdmin: false);
        Assert.Equal(100, completed.ProgressPercentage);
        Assert.NotNull(completed.EndDate);
    }
}
