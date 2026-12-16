using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Helpers;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Ecommerce;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Controllers.API.Ecommerce;

[Route("api/orders")]
public sealed class OrdersController : EcommerceApiBaseController
{
    private readonly IOrderService _orderService;
    private readonly IAntiforgery _antiforgery;

    public OrdersController(IOrderService orderService, IAntiforgery antiforgery)
    {
        _orderService = orderService;
        _antiforgery = antiforgery;
    }

    /// <summary>
    /// Lists orders (own orders for customers, all orders for Administrators) with filtering and pagination.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<OrderListItemDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] OrderFilterQueryDto filter, CancellationToken cancellationToken)
    {
        var orders = await _orderService.GetPagedAsync(CurrentUserId, IsCurrentUserAdmin, filter, cancellationToken);
        return OkResponse(orders, "Orders retrieved.");
    }

    /// <summary>
    /// Retrieves full details for a single order.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<OrderDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var order = await _orderService.GetByIdAsync(id, CurrentUserId, IsCurrentUserAdmin, cancellationToken);
        return OkResponse(order, "Order details retrieved.");
    }

    /// <summary>
    /// Updates order status (Administrator only). Restores stock automatically if cancelled or returned.
    /// </summary>
    [HttpPut("{id:int}/status")]
    [Authorize(AuthenticationSchemes = "Identity.Application,Bearer", Roles = AppConstants.Roles.Admin)]
    [ProducesResponseType(typeof(ApiResponse<OrderDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateOrderStatusDto dto, CancellationToken cancellationToken)
    {
        if (!await ValidateCookieAntiforgeryAsync(_antiforgery))
            return AntiforgeryBadRequest();

        var updated = await _orderService.UpdateStatusAsync(id, dto, cancellationToken);
        return OkResponse(updated, $"Order status updated to {updated.OrderStatus}.");
    }

    /// <summary>
    /// Cancels an eligible order (Pending, Confirmed, Processing) and restores stock if deducted.
    /// </summary>
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(typeof(ApiResponse<OrderDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        if (!await ValidateCookieAntiforgeryAsync(_antiforgery))
            return AntiforgeryBadRequest();

        var cancelled = await _orderService.CancelOrderAsync(id, CurrentUserId, IsCurrentUserAdmin, cancellationToken);
        return OkResponse(cancelled, "Order cancelled successfully.");
    }

    /// <summary>
    /// Retrieves E-Commerce Admin Dashboard KPIs, low-stock alerts, recent orders, and transactions (Admin only).
    /// </summary>
    [HttpGet("admin/dashboard")]
    [Authorize(AuthenticationSchemes = "Identity.Application,Bearer", Roles = AppConstants.Roles.Admin)]
    [ProducesResponseType(typeof(ApiResponse<AdminEcommerceDashboardDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAdminDashboard(CancellationToken cancellationToken)
    {
        var dashboard = await _orderService.GetAdminDashboardAsync(cancellationToken);
        return OkResponse(dashboard, "Admin e-commerce dashboard retrieved.");
    }
}
