using Microsoft.AspNetCore.Identity;

namespace MyPracticeHub.Models.Entities;

/// <summary>
/// Custom Identity user representing a developer practicing in MyPracticeHub.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public string? JobTitle { get; set; }
    public string? Bio { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;

    public ICollection<PracticeProject> Projects { get; set; } = new List<PracticeProject>();
    public ICollection<ProjectCategory> CustomCategories { get; set; } = new List<ProjectCategory>();
    public ICollection<ProjectActivity> Activities { get; set; } = new List<ProjectActivity>();
}
