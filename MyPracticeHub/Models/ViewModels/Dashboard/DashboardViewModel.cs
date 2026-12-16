using MyPracticeHub.Models.DTOs.Dashboard;

namespace MyPracticeHub.Models.ViewModels.Dashboard;

public sealed class DashboardViewModel
{
    public string UserFullName { get; set; } = string.Empty;
    public bool IsAdmin { get; set; }
    public DashboardSummaryDto Summary { get; set; } = new();
}
