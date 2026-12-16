using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Ecommerce;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Controllers.API.Ecommerce;

[Route("api/cart")]
public sealed class CartController : EcommerceApiBaseController
{
    private readonly ICartService _cartService;
    private readonly IAntiforgery _antiforgery;

    public CartController(ICartService cartService, IAntiforgery antiforgery)
    {
        _cartService = cartService;
        _antiforgery = antiforgery;
    }

   
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<CartDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCart(CancellationToken cancellationToken)
    {
        var userId = TryGetUserId();
        var guestToken = GetGuestCartToken();
        var cart = await _cartService.GetCartAsync(userId, guestToken, cancellationToken);
        return OkResponse(cart, "Shopping cart retrieved.");
    }


    [HttpPost("items")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<CartDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddItem([FromBody] AddToCartDto dto, CancellationToken cancellationToken)
    {
        if (!await ValidateCookieAntiforgeryAsync(_antiforgery))
            return AntiforgeryBadRequest();

        var userId = TryGetUserId();
        var guestToken = userId is null ? GetOrCreateGuestCartToken() : GetGuestCartToken();
        var cart = await _cartService.AddItemAsync(userId, guestToken, dto, cancellationToken);
        return OkResponse(cart, "Item added to cart.");
    }

    [HttpPut("items/{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<CartDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateItem(int id, [FromBody] UpdateCartItemDto dto, CancellationToken cancellationToken)
    {
        if (!await ValidateCookieAntiforgeryAsync(_antiforgery))
            return AntiforgeryBadRequest();

        var cart = await _cartService.UpdateItemQuantityAsync(TryGetUserId(), GetGuestCartToken(), id, dto, cancellationToken);
        return OkResponse(cart, "Cart item updated.");
    }

 
    [HttpDelete("items/{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<CartDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveItem(int id, CancellationToken cancellationToken)
    {
        if (!await ValidateCookieAntiforgeryAsync(_antiforgery))
            return AntiforgeryBadRequest();

        var cart = await _cartService.RemoveItemAsync(TryGetUserId(), GetGuestCartToken(), id, cancellationToken);
        return OkResponse(cart, "Item removed from cart.");
    }

 
    [HttpDelete]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<CartDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ClearCart(CancellationToken cancellationToken)
    {
        if (!await ValidateCookieAntiforgeryAsync(_antiforgery))
            return AntiforgeryBadRequest();

        var cart = await _cartService.ClearCartAsync(TryGetUserId(), GetGuestCartToken(), cancellationToken);
        return OkResponse(cart, "Shopping cart cleared.");
    }
}
