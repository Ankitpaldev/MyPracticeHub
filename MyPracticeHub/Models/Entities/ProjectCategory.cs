namespace MyPracticeHub.Models.Entities;

/// <summary>
/// Represents a practice topic/category (predefined or user-created).
/// </summary>
public class ProjectCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string IconClass { get; set; } = "bi-folder2-open";
    public string ColorHex { get; set; } = "#4f46e5";
    public bool IsPredefined { get; set; }
    public int DisplayOrder { get; set; }
    public string? CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser? CreatedByUser { get; set; }
    public ICollection<PracticeProject> Projects { get; set; } = new List<PracticeProject>();
}
