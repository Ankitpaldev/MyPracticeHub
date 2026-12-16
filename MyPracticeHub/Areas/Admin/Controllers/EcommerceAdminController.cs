using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Helpers;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppConstants.Roles.Admin)]
public sealed class EcommerceAdminController : Controller
{
    private readonly IOrderService _orderService;
    private readonly IProductService _productService;

    public EcommerceAdminController(IOrderService orderService, IProductService productService)
    {
        _orderService = orderService;
        _productService = productService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var dashboard = await _orderService.GetAdminDashboardAsync(cancellationToken);
        return View(dashboard);
    }

    [HttpGet]
    public async Task<IActionResult> Products(CancellationToken cancellationToken)
    {
        var categories = await _productService.GetCategoriesAsync(cancellationToken);
        return View(categories);
    }

    [HttpGet]
    public IActionResult Orders() => View();
}
