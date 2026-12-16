using MyPracticeHub.Models.Enums;

namespace MyPracticeHub.Models.Entities;

/// <summary>
/// Core aggregate representing a hands-on ASP.NET Core / C# practice project.
/// </summary>
public class PracticeProject
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public DifficultyLevel DifficultyLevel { get; set; } = DifficultyLevel.Intermediate;
    public ProjectStatus Status { get; set; } = ProjectStatus.NotStarted;
    public int ProgressPercentage { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? LearningNotes { get; set; }
    public string? RepositoryUrl { get; set; }
    public string? DemoUrl { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ProjectCategory Category { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
    public ICollection<ProjectTechnology> Technologies { get; set; } = new List<ProjectTechnology>();
    public ICollection<ProjectNote> Notes { get; set; } = new List<ProjectNote>();
    public ICollection<ProjectActivity> Activities { get; set; } = new List<ProjectActivity>();
}
