using Microsoft.EntityFrameworkCore;
using MyPracticeHub.Data;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Repositories.Interfaces;

namespace MyPracticeHub.Repositories.Implementations;

public sealed class CartRepository : Repository<ShoppingCart>, ICartRepository
{
    public CartRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<ShoppingCart?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default) =>
        await Context.ShoppingCarts
            .Include(c => c.Items)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

    public async Task<ShoppingCart?> GetByGuestTokenAsync(string guestToken, CancellationToken cancellationToken = default) =>
        await Context.ShoppingCarts
            .Include(c => c.Items)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.GuestCartToken == guestToken, cancellationToken);

    public async Task<CartItem?> GetItemByIdAsync(int itemId, CancellationToken cancellationToken = default) =>
        await Context.CartItems
            .Include(i => i.ShoppingCart)
            .Include(i => i.Product)
            .FirstOrDefaultAsync(i => i.Id == itemId, cancellationToken);
}
