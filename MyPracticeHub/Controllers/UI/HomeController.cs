using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Extensions;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Models.ViewModels;
using MyPracticeHub.Models.ViewModels.Dashboard;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Controllers.UI;

[Authorize]
public sealed class HomeController : Controller
{
    private readonly IDashboardService _dashboardService;
    private readonly UserManager<ApplicationUser> _userManager;

    public HomeController(
        IDashboardService dashboardService,
        UserManager<ApplicationUser> userManager)
    {
        _dashboardService = dashboardService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var isAdmin = User.IsAdmin();
        var user = await _userManager.FindByIdAsync(userId);
        var summary = await _dashboardService.GetSummaryAsync(userId, isAdmin, cancellationToken);

        var vm = new DashboardViewModel
        {
            UserFullName = user?.FullName ?? User.Identity?.Name ?? "Developer",
            IsAdmin = isAdmin,
            Summary = summary
        };

        return View(vm);
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error(int? statusCode = null)
    {
        var code = statusCode ?? HttpContext.Response.StatusCode;
        var message = code switch
        {
            404 => "The requested page or resource could not be found.",
            403 => "You do not have permission to access this resource.",
            _ => "An unexpected error occurred while processing your request."
        };

        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
            StatusCode = code,
            Message = message
        });
    }
}
