using MyPracticeHub.Models.DTOs.Categories;

namespace MyPracticeHub.Models.ViewModels.Admin;

public sealed class AdminDashboardViewModel
{
    public int TotalUsers { get; set; }
    public int TotalProjects { get; set; }
    public int TotalCategories { get; set; }
    public int CompletedProjects { get; set; }
    public IReadOnlyList<AdminUserRowViewModel> Users { get; set; } = Array.Empty<AdminUserRowViewModel>();
    public IReadOnlyList<CategoryDto> Categories { get; set; } = Array.Empty<CategoryDto>();
}

public sealed class AdminUserRowViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? JobTitle { get; set; }
    public bool IsActive { get; set; }
    public int ProjectCount { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
    public DateTime CreatedAt { get; set; }
}
