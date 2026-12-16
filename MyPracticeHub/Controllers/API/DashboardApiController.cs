using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Dashboard;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Controllers.API;

[Route("api/dashboard")]
public sealed class DashboardApiController : BaseApiController
{
    private readonly IDashboardService _dashboardService;

    public DashboardApiController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    /// <summary>
    /// Returns dashboard KPI totals, learning progress, category breakdown, and recent activity feed.
    /// </summary>
    [HttpGet]
    [HttpGet("summary")]
    [ProducesResponseType(typeof(ApiResponse<DashboardSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        var summary = await _dashboardService.GetSummaryAsync(CurrentUserId, IsCurrentUserAdmin, cancellationToken);
        return OkResponse(summary, "Dashboard summary retrieved.");
    }
}
