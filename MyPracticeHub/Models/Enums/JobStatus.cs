namespace MyPracticeHub.Models.Enums;

/// <summary>
/// Lifecycle status of a persisted background job.
/// </summary>
public enum JobStatus
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    Failed = 3,
    Cancelled = 4
}
