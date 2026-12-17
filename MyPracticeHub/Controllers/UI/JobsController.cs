using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MyPracticeHub.Controllers.UI;

/// <summary>
/// Serves the Background Job Monitoring Dashboard Razor View.
/// Data loading, filtering, submission, retry, and cancellation communicate via AJAX with /api/jobs.
/// </summary>
[Authorize]
public sealed class JobsController : Controller
{
    [HttpGet]
    public IActionResult Index() => View();
}
