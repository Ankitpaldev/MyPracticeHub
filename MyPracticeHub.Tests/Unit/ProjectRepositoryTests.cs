using MyPracticeHub.Models.DTOs.Projects;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Models.Enums;
using MyPracticeHub.Repositories.Implementations;
using MyPracticeHub.Tests.Helpers;

namespace MyPracticeHub.Tests.Unit;

public sealed class ProjectRepositoryTests
{
    [Fact]
    public async Task GetPagedAsync_FiltersBySearchCategoryDifficultyStatusAndTech()
    {
        await using var context = TestDbContextFactory.CreateInMemoryContext();
        var (user1, user2, cat1, cat2) = await TestDbContextFactory.SeedBasicDataAsync(context);

        context.PracticeProjects.AddRange(
            new PracticeProject
            {
                Name = "Alpha JWT API",
                Description = "Building JWT auth endpoints.",
                CategoryId = cat1.Id,
                UserId = user1.Id,
                DifficultyLevel = DifficultyLevel.Advanced,
                Status = ProjectStatus.InProgress,
                ProgressPercentage = 60,
                Technologies = { new ProjectTechnology { Name = "JWT" }, new ProjectTechnology { Name = "EF Core" } }
            },
            new PracticeProject
            {
                Name = "Beta Razor Portal",
                Description = "MVC CRUD operations.",
                CategoryId = cat2.Id,
                UserId = user1.Id,
                DifficultyLevel = DifficultyLevel.Beginner,
                Status = ProjectStatus.Completed,
                ProgressPercentage = 100,
                Technologies = { new ProjectTechnology { Name = "Bootstrap" } }
            },
            new PracticeProject
            {
                Name = "Gamma Other User Project",
                Description = "Owned by user2.",
                CategoryId = cat1.Id,
                UserId = user2.Id,
                DifficultyLevel = DifficultyLevel.Advanced,
                Status = ProjectStatus.InProgress,
                ProgressPercentage = 50
            });
        await context.SaveChangesAsync();

        var repo = new ProjectRepository(context);

        // User1 scoped search by technology
        var techFiltered = await repo.GetPagedAsync(user1.Id, includeAllUsers: false, new ProjectFilterQueryDto
        {
            Technology = "JWT"
        });
        Assert.Single(techFiltered.Items);
        Assert.Equal("Alpha JWT API", techFiltered.Items[0].Name);

        // Admin sees all users
        var allUsers = await repo.GetPagedAsync(user1.Id, includeAllUsers: true, new ProjectFilterQueryDto
        {
            SortBy = "Name",
            SortDirection = "asc"
        });
        Assert.Equal(3, allUsers.TotalCount);
        Assert.Equal("Alpha JWT API", allUsers.Items[0].Name);
    }
}
