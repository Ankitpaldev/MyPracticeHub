using MyPracticeHub.Models.Enums;

namespace MyPracticeHub.Models.Entities;

/// <summary>
/// Audit/activity timeline entry for dashboard recent activities.
/// </summary>
public class ProjectActivity
{
    public int Id { get; set; }
    public int? PracticeProjectId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ActivityType ActionType { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public PracticeProject? PracticeProject { get; set; }
    public ApplicationUser User { get; set; } = null!;
}
