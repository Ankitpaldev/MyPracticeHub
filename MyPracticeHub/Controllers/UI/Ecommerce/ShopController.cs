using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Controllers.API.Ecommerce;
using MyPracticeHub.Models.DTOs.Ecommerce;
using MyPracticeHub.Models.ViewModels.Ecommerce;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Controllers.UI.Ecommerce;

[Authorize]
public sealed class ShopController : Controller
{
    private readonly IProductService _productService;
    private readonly ICartService _cartService;

    public ShopController(IProductService productService, ICartService cartService)
    {
        _productService = productService;
        _cartService = cartService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Index([FromQuery] ProductFilterQueryDto filter, CancellationToken cancellationToken)
    {
        var products = await _productService.GetPagedAsync(filter, cancellationToken);
        var categories = await _productService.GetCategoriesAsync(cancellationToken);
        var cart = await _cartService.GetCartAsync(GetUserIdOrNull(), GetGuestToken(), cancellationToken);

        return View(new ProductListViewModel
        {
            Products = products,
            Categories = categories,
            Filter = filter,
            CartItemCount = cart.TotalItems
        });
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var product = await _productService.GetByIdAsync(id, includeInactive: false, cancellationToken);
        var related = await _productService.GetPagedAsync(new ProductFilterQueryDto
        {
            CategoryId = product.CategoryId,
            PageSize = 4
        }, cancellationToken);

        var cart = await _cartService.GetCartAsync(GetUserIdOrNull(), GetGuestToken(), cancellationToken);

        return View(new ProductDetailViewModel
        {
            Product = product,
            RelatedProducts = related.Items.Where(p => p.ProductId != id).Take(3).ToList(),
            CartItemCount = cart.TotalItems
        });
    }

    private string? GetUserIdOrNull() =>
        User.Identity?.IsAuthenticated == true ? User.FindFirstValue(ClaimTypes.NameIdentifier) : null;

    private string? GetGuestToken() =>
        Request.Cookies.TryGetValue(EcommerceApiBaseController.GuestCartCookieName, out var token) ? token : null;
}
