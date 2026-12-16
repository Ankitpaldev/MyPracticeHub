using MyPracticeHub.Helpers;
using MyPracticeHub.Models.DTOs.Ecommerce;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Repositories.Interfaces;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Services.Implementations;

public sealed class CartService : ICartService
{
    private readonly ICartRepository _cartRepository;
    private readonly IProductRepository _productRepository;

    public CartService(ICartRepository cartRepository, IProductRepository productRepository)
    {
        _cartRepository = cartRepository;
        _productRepository = productRepository;
    }

    public async Task<CartDto> GetCartAsync(string? userId, string? guestToken, CancellationToken cancellationToken = default)
    {
        var cart = await ResolveExistingCartAsync(userId, guestToken, cancellationToken);
        return cart is null ? new CartDto() : OrderPricingHelper.BuildCartDto(cart);
    }

    public async Task<CartDto> AddItemAsync(string? userId, string? guestToken, AddToCartDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.Quantity <= 0)
            throw new BadRequestException("Quantity must be at least 1.");

        var product = await _productRepository.GetDetailedByIdAsync(dto.ProductId, cancellationToken)
            ?? throw new NotFoundException($"Product with ID {dto.ProductId} was not found.");

        if (!product.IsActive)
            throw new BadRequestException($"'{product.ProductName}' is no longer available for purchase.");

        if (product.StockQuantity <= 0)
            throw new ConflictException($"'{product.ProductName}' is currently out of stock.");

        var cart = await GetOrCreateCartAsync(userId, guestToken, cancellationToken);
        var existingItem = cart.Items.FirstOrDefault(i => i.ProductId == product.ProductId);
        var desiredQuantity = (existingItem?.Quantity ?? 0) + dto.Quantity;

        if (desiredQuantity > product.StockQuantity)
        {
            throw new ConflictException(
                $"Only {product.StockQuantity} unit(s) of '{product.ProductName}' are available in stock.");
        }

        var now = DateTime.UtcNow;
        if (existingItem is null)
        {
            cart.Items.Add(new CartItem
            {
                ShoppingCartId = cart.Id,
                ProductId = product.ProductId,
                Quantity = desiredQuantity,
                AddedAt = now,
                UpdatedAt = now
            });
        }
        else
        {
            existingItem.Quantity = desiredQuantity;
            existingItem.UpdatedAt = now;
        }

        cart.UpdatedAt = now;
        await _cartRepository.SaveChangesAsync(cancellationToken);

        var refreshed = await ResolveExistingCartAsync(userId, guestToken, cancellationToken);
        return OrderPricingHelper.BuildCartDto(refreshed!);
    }

    public async Task<CartDto> UpdateItemQuantityAsync(
        string? userId,
        string? guestToken,
        int itemId,
        UpdateCartItemDto dto,
        CancellationToken cancellationToken = default)
    {
        var cart = await ResolveExistingCartAsync(userId, guestToken, cancellationToken)
            ?? throw new NotFoundException("Shopping cart not found.");

        var item = cart.Items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new NotFoundException($"Cart item with ID {itemId} was not found.");

        if (dto.Quantity <= 0)
        {
            cart.Items.Remove(item);
        }
        else
        {
            if (!item.Product.IsActive)
                throw new BadRequestException($"'{item.Product.ProductName}' is no longer available.");

            if (dto.Quantity > item.Product.StockQuantity)
            {
                throw new ConflictException(
                    $"Only {item.Product.StockQuantity} unit(s) of '{item.Product.ProductName}' are available in stock.");
            }

            item.Quantity = dto.Quantity;
            item.UpdatedAt = DateTime.UtcNow;
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await _cartRepository.SaveChangesAsync(cancellationToken);

        var refreshed = await ResolveExistingCartAsync(userId, guestToken, cancellationToken);
        return refreshed is null ? new CartDto() : OrderPricingHelper.BuildCartDto(refreshed);
    }

    public async Task<CartDto> RemoveItemAsync(string? userId, string? guestToken, int itemId, CancellationToken cancellationToken = default)
    {
        var cart = await ResolveExistingCartAsync(userId, guestToken, cancellationToken)
            ?? throw new NotFoundException("Shopping cart not found.");

        var item = cart.Items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new NotFoundException($"Cart item with ID {itemId} was not found.");

        cart.Items.Remove(item);
        cart.UpdatedAt = DateTime.UtcNow;
        await _cartRepository.SaveChangesAsync(cancellationToken);

        var refreshed = await ResolveExistingCartAsync(userId, guestToken, cancellationToken);
        return refreshed is null ? new CartDto() : OrderPricingHelper.BuildCartDto(refreshed);
    }

    public async Task<CartDto> ClearCartAsync(string? userId, string? guestToken, CancellationToken cancellationToken = default)
    {
        var cart = await ResolveExistingCartAsync(userId, guestToken, cancellationToken);
        if (cart is not null && cart.Items.Count > 0)
        {
            cart.Items.Clear();
            cart.UpdatedAt = DateTime.UtcNow;
            await _cartRepository.SaveChangesAsync(cancellationToken);
        }

        return new CartDto();
    }

    public async Task MergeGuestCartIntoUserCartAsync(string guestToken, string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(guestToken) || string.IsNullOrWhiteSpace(userId))
            return;

        var guestCart = await _cartRepository.GetByGuestTokenAsync(guestToken, cancellationToken);
        if (guestCart is null || !guestCart.Items.Any())
            return;

        var userCart = await _cartRepository.GetByUserIdAsync(userId, cancellationToken);
        var now = DateTime.UtcNow;

        if (userCart is null)
        {
            guestCart.UserId = userId;
            guestCart.GuestCartToken = null;
            guestCart.UpdatedAt = now;
            await _cartRepository.SaveChangesAsync(cancellationToken);
            return;
        }

        foreach (var gItem in guestCart.Items)
        {
            var existing = userCart.Items.FirstOrDefault(i => i.ProductId == gItem.ProductId);
            var maxStock = Math.Max(0, gItem.Product.StockQuantity);
            if (maxStock == 0) continue;

            if (existing is null)
            {
                userCart.Items.Add(new CartItem
                {
                    ShoppingCartId = userCart.Id,
                    ProductId = gItem.ProductId,
                    Quantity = Math.Min(gItem.Quantity, maxStock),
                    AddedAt = now,
                    UpdatedAt = now
                });
            }
            else
            {
                existing.Quantity = Math.Min(existing.Quantity + gItem.Quantity, maxStock);
                existing.UpdatedAt = now;
            }
        }

        _cartRepository.Remove(guestCart);
        userCart.UpdatedAt = now;
        await _cartRepository.SaveChangesAsync(cancellationToken);
    }

    private async Task<ShoppingCart?> ResolveExistingCartAsync(string? userId, string? guestToken, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(userId))
        {
            if (!string.IsNullOrEmpty(guestToken))
            {
                await MergeGuestCartIntoUserCartAsync(guestToken, userId, cancellationToken);
            }
            return await _cartRepository.GetByUserIdAsync(userId, cancellationToken);
        }

        if (!string.IsNullOrEmpty(guestToken))
        {
            return await _cartRepository.GetByGuestTokenAsync(guestToken, cancellationToken);
        }

        return null;
    }

    private async Task<ShoppingCart> GetOrCreateCartAsync(string? userId, string? guestToken, CancellationToken cancellationToken)
    {
        var existing = await ResolveExistingCartAsync(userId, guestToken, cancellationToken);
        if (existing is not null)
            return existing;

        if (string.IsNullOrEmpty(userId) && string.IsNullOrEmpty(guestToken))
            throw new BadRequestException("Unable to identify shopping cart session.");

        var now = DateTime.UtcNow;
        var cart = new ShoppingCart
        {
            UserId = string.IsNullOrEmpty(userId) ? null : userId,
            GuestCartToken = string.IsNullOrEmpty(userId) ? guestToken : null,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _cartRepository.AddAsync(cart, cancellationToken);
        await _cartRepository.SaveChangesAsync(cancellationToken);
        return cart;
    }
}
