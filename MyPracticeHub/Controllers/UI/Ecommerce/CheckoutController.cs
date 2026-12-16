using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Controllers.API.Ecommerce;
using MyPracticeHub.Extensions;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Models.ViewModels.Ecommerce;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Controllers.UI.Ecommerce;

[Authorize]
public sealed class CheckoutController : Controller
{
    private readonly ICartService _cartService;
    private readonly ICheckoutService _checkoutService;
    private readonly UserManager<ApplicationUser> _userManager;

    public CheckoutController(
        ICartService cartService,
        ICheckoutService checkoutService,
        UserManager<ApplicationUser> userManager)
    {
        _cartService = cartService;
        _checkoutService = checkoutService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        Request.Cookies.TryGetValue(EcommerceApiBaseController.GuestCartCookieName, out var guestToken);

        var cart = await _cartService.GetCartAsync(userId, guestToken, cancellationToken);
        if (cart.Items.Count == 0)
        {
            TempData["ErrorMessage"] = "Your shopping cart is empty. Add products before checking out.";
            return RedirectToAction("Index", "Shop");
        }

        var user = await _userManager.FindByIdAsync(userId);
        return View(new CheckoutViewModel
        {
            Cart = cart,
            FullName = user?.FullName ?? string.Empty,
            Email = user?.Email ?? string.Empty,
            PhoneNumber = user?.PhoneNumber ?? string.Empty
        });
    }

    [HttpGet]
    public async Task<IActionResult> Confirmation(int orderId, CancellationToken cancellationToken)
    {
        var summary = await _checkoutService.GetOrderSummaryAsync(orderId, User.GetUserId(), User.IsAdmin(), cancellationToken);
        return View(new OrderDetailsViewModel
        {
            Order = summary,
            IsAdminView = User.IsAdmin()
        });
    }
}
