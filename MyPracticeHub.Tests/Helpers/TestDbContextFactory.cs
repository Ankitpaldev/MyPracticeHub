using Microsoft.EntityFrameworkCore;
using MyPracticeHub.Data;
using MyPracticeHub.Models.Entities;

namespace MyPracticeHub.Tests.Helpers;

public static class TestDbContextFactory
{
    public static ApplicationDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    public static async Task<(ApplicationUser User1, ApplicationUser User2, ProjectCategory PredefinedCat, ProjectCategory CustomCat)>
        SeedBasicDataAsync(ApplicationDbContext context)
    {
        var user1 = new ApplicationUser
        {
            Id = "user-1",
            UserName = "user1@test.dev",
            Email = "user1@test.dev",
            FullName = "Developer One",
            IsActive = true
        };
        var user2 = new ApplicationUser
        {
            Id = "user-2",
            UserName = "user2@test.dev",
            Email = "user2@test.dev",
            FullName = "Developer Two",
            IsActive = true
        };

        var predefined = new ProjectCategory
        {
            Id = 1,
            Name = "Web API Development",
            Slug = "web-api-development",
            IsPredefined = true,
            DisplayOrder = 1
        };
        var custom = new ProjectCategory
        {
            Id = 2,
            Name = "Custom Track",
            Slug = "custom-track",
            IsPredefined = false,
            DisplayOrder = 2,
            CreatedByUserId = user1.Id
        };

        await context.Users.AddRangeAsync(user1, user2);
        await context.ProjectCategories.AddRangeAsync(predefined, custom);
        await context.SaveChangesAsync();

        return (user1, user2, predefined, custom);
    }
}
