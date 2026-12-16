namespace MyPracticeHub.Models.Entities;

/// <summary>
/// Technology/library used inside a practice project (e.g., EF Core, SignalR, Redis).
/// </summary>
public class ProjectTechnology
{
    public int Id { get; set; }
    public int PracticeProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Version { get; set; }
    public string? CategoryTag { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public PracticeProject PracticeProject { get; set; } = null!;
}
