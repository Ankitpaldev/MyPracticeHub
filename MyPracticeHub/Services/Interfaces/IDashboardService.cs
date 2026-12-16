using MyPracticeHub.Models.DTOs.Dashboard;

namespace MyPracticeHub.Services.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(string userId, bool isAdmin, CancellationToken cancellationToken = default);
}
