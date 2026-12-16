using MyPracticeHub.Models.DTOs.Ecommerce;

namespace MyPracticeHub.Services.Interfaces;

public interface ICheckoutService
{
    Task<OrderDetailDto> PlaceOrderAsync(
        string customerId,
        string? guestCartToken,
        CheckoutRequestDto dto,
        CancellationToken cancellationToken = default);

    Task<OrderDetailDto> GetOrderSummaryAsync(
        int orderId,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}
