using MyPracticeHub.Models.ViewModels.Admin;

namespace MyPracticeHub.Services.Interfaces;

public interface IAdminService
{
    Task<AdminDashboardViewModel> GetAdminDashboardAsync(CancellationToken cancellationToken = default);
    Task ToggleUserActiveAsync(string targetUserId, string currentAdminId, CancellationToken cancellationToken = default);
    Task ToggleAdminRoleAsync(string targetUserId, string currentAdminId, CancellationToken cancellationToken = default);
}
