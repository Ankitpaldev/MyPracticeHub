using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Controllers.API.Ecommerce;
using MyPracticeHub.Models.ViewModels.Ecommerce;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Controllers.UI.Ecommerce;

[AllowAnonymous]
public sealed class CartController : Controller
{
    private readonly ICartService _cartService;

    public CartController(ICartService cartService)
    {
        _cartService = cartService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = User.Identity?.IsAuthenticated == true ? User.FindFirstValue(ClaimTypes.NameIdentifier) : null;
        Request.Cookies.TryGetValue(EcommerceApiBaseController.GuestCartCookieName, out var guestToken);

        var cart = await _cartService.GetCartAsync(userId, guestToken, cancellationToken);
        return View(new CartViewModel { Cart = cart });
    }
}
