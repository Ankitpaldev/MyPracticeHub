using MyPracticeHub.Models.Entities;

namespace MyPracticeHub.Repositories.Interfaces;

public interface ICartRepository : IRepository<ShoppingCart>
{
    Task<ShoppingCart?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<ShoppingCart?> GetByGuestTokenAsync(string guestToken, CancellationToken cancellationToken = default);
    Task<CartItem?> GetItemByIdAsync(int itemId, CancellationToken cancellationToken = default);
}
