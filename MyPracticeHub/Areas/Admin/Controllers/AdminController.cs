using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Extensions;
using MyPracticeHub.Helpers;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppConstants.Roles.Admin)]
public sealed class AdminController : Controller
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService)
    {
        _adminService = adminService;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var vm = await _adminService.GetAdminDashboardAsync(cancellationToken);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserActive(string userId, CancellationToken cancellationToken)
    {
        try
        {
            await _adminService.ToggleUserActiveAsync(userId, User.GetUserId(), cancellationToken);
            TempData["SuccessMessage"] = "User activation status updated.";
        }
        catch (AppException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleAdminRole(string userId, CancellationToken cancellationToken)
    {
        try
        {
            await _adminService.ToggleAdminRoleAsync(userId, User.GetUserId(), cancellationToken);
            TempData["SuccessMessage"] = "User role updated.";
        }
        catch (AppException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }
}
