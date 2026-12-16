using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Extensions;
using MyPracticeHub.Models.ViewModels.Ecommerce;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Controllers.UI.Ecommerce;

[Authorize]
public sealed class OrderController : Controller
{
    private readonly IOrderService _orderService;

    public OrderController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpGet]
    public IActionResult Index() => View();

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var order = await _orderService.GetByIdAsync(id, User.GetUserId(), User.IsAdmin(), cancellationToken);
        return View(new OrderDetailsViewModel
        {
            Order = order,
            IsAdminView = User.IsAdmin()
        });
    }
}
