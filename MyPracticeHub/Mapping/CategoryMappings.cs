using MyPracticeHub.Models.DTOs.Auth;
using MyPracticeHub.Models.DTOs.Categories;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Models.Enums;

namespace MyPracticeHub.Mapping;

public static class CategoryMappings
{
    public static CategoryDto ToDto(this ProjectCategory entity, string? filterByUserId = null)
    {
        var scopedProjects = string.IsNullOrEmpty(filterByUserId)
            ? entity.Projects
            : entity.Projects.Where(p => p.UserId == filterByUserId);

        var projectList = scopedProjects.ToList();

        return new CategoryDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Slug = entity.Slug,
            Description = entity.Description,
            IconClass = entity.IconClass,
            ColorHex = entity.ColorHex,
            IsPredefined = entity.IsPredefined,
            DisplayOrder = entity.DisplayOrder,
            ProjectCount = projectList.Count,
            CompletedProjectCount = projectList.Count(p => p.Status == ProjectStatus.Completed),
            CreatedByUserId = entity.CreatedByUserId,
            CreatedAt = entity.CreatedAt
        };
    }
}

public static class UserMappings
{
    public static UserProfileDto ToProfileDto(this ApplicationUser user, IList<string> roles) =>
        new()
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            JobTitle = user.JobTitle,
            Bio = user.Bio,
            Roles = roles.ToList(),
            CreatedAt = user.CreatedAt
        };
}
