using MyPracticeHub.Models.Enums;

namespace MyPracticeHub.Models.Entities;

/// <summary>
/// Timestamped learning note or architectural takeaway recorded for a practice project.
/// </summary>
public class ProjectNote
{
    public int Id { get; set; }
    public int PracticeProjectId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public NoteType NoteType { get; set; } = NoteType.General;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public PracticeProject PracticeProject { get; set; } = null!;
}
