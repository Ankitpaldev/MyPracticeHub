using MyPracticeHub.Models.DTOs.Ecommerce;

namespace MyPracticeHub.Services.Interfaces;

public interface ICartService
{
    Task<CartDto> GetCartAsync(string? userId, string? guestToken, CancellationToken cancellationToken = default);
    Task<CartDto> AddItemAsync(string? userId, string? guestToken, AddToCartDto dto, CancellationToken cancellationToken = default);
    Task<CartDto> UpdateItemQuantityAsync(string? userId, string? guestToken, int itemId, UpdateCartItemDto dto, CancellationToken cancellationToken = default);
    Task<CartDto> RemoveItemAsync(string? userId, string? guestToken, int itemId, CancellationToken cancellationToken = default);
    Task<CartDto> ClearCartAsync(string? userId, string? guestToken, CancellationToken cancellationToken = default);
    Task MergeGuestCartIntoUserCartAsync(string guestToken, string userId, CancellationToken cancellationToken = default);
}
