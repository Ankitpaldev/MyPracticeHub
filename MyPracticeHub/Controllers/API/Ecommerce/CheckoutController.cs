using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Ecommerce;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Controllers.API.Ecommerce;

[Route("api/checkout")]
public sealed class CheckoutController : EcommerceApiBaseController
{
    private readonly ICheckoutService _checkoutService;
    private readonly IAntiforgery _antiforgery;

    public CheckoutController(ICheckoutService checkoutService, IAntiforgery antiforgery)
    {
        _checkoutService = checkoutService;
        _antiforgery = antiforgery;
    }

    /// <summary>
    /// Validates cart and stock, recalculates totals on the server, creates an order inside a transaction,
    /// processes simulated payment or COD, and deducts inventory atomically.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<OrderDetailDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PlaceOrder([FromBody] CheckoutRequestDto dto, CancellationToken cancellationToken)
    {
        if (!await ValidateCookieAntiforgeryAsync(_antiforgery))
            return AntiforgeryBadRequest();

        var order = await _checkoutService.PlaceOrderAsync(CurrentUserId, GetGuestCartToken(), dto, cancellationToken);
        return CreatedAtAction(
            nameof(GetOrderSummary),
            new { orderId = order.OrderId },
            ApiResponse<OrderDetailDto>.Ok(order, "Order processed."));
    }

    /// <summary>
    /// Retrieves full checkout confirmation summary for an order.
    /// </summary>
    [HttpGet("{orderId:int}/summary")]
    [ProducesResponseType(typeof(ApiResponse<OrderDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOrderSummary(int orderId, CancellationToken cancellationToken)
    {
        var summary = await _checkoutService.GetOrderSummaryAsync(orderId, CurrentUserId, IsCurrentUserAdmin, cancellationToken);
        return OkResponse(summary, "Order summary retrieved.");
    }
}
