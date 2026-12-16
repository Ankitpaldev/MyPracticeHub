using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MyPracticeHub.Controllers.UI;

/// <summary>
/// Serves the Employee Management MVC Razor View.
/// All data CRUD, search, filtering, and pagination communicate via AJAX with /api/EmployeeManagementSystem.
/// </summary>
[Authorize]
public sealed class EmployeeController : Controller
{
    [HttpGet]
    public IActionResult Index() => View();

    [HttpGet("/EmployeeManagementSystem")]
    public IActionResult EmployeeManagementSystemAlias() => RedirectToAction(nameof(Index));
}
