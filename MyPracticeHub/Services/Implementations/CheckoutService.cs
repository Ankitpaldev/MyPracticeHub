using Microsoft.EntityFrameworkCore;
using MyPracticeHub.Data;
using MyPracticeHub.Helpers;
using MyPracticeHub.Mapping;
using MyPracticeHub.Models.DTOs.Ecommerce;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Models.Enums;
using MyPracticeHub.Repositories.Interfaces;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Services.Implementations;

public sealed class CheckoutService : ICheckoutService
{
    private readonly ApplicationDbContext _context;
    private readonly ICartRepository _cartRepository;
    private readonly ICartService _cartService;
    private readonly IOrderRepository _orderRepository;

    public CheckoutService(
        ApplicationDbContext context,
        ICartRepository cartRepository,
        ICartService cartService,
        IOrderRepository orderRepository)
    {
        _context = context;
        _cartRepository = cartRepository;
        _cartService = cartService;
        _orderRepository = orderRepository;
    }

    public async Task<OrderDetailDto> PlaceOrderAsync(
        string customerId,
        string? guestCartToken,
        CheckoutRequestDto dto,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(dto.IdempotencyKey))
        {
            var existingOrder = await _orderRepository.GetByIdempotencyKeyAsync(
                customerId,
                dto.IdempotencyKey.Trim(),
                cancellationToken);
            if (existingOrder is not null)
            {
                return existingOrder.ToDetailDto();
            }
        }

        if (!string.IsNullOrWhiteSpace(guestCartToken))
        {
            await _cartService.MergeGuestCartIntoUserCartAsync(guestCartToken, customerId, cancellationToken);
        }

        if (_context.Database.IsRelational())
        {
            var strategy = _context.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);
                var result = await ExecuteCheckoutCoreAsync(customerId, dto, cancellationToken);
                await tx.CommitAsync(cancellationToken);
                return result;
            });
        }

        return await ExecuteCheckoutCoreAsync(customerId, dto, cancellationToken);
    }

    public async Task<OrderDetailDto> GetOrderSummaryAsync(
        int orderId,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetDetailedByIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException($"Order with ID {orderId} was not found.");

        if (!isAdmin && order.CustomerId != userId)
        {
            throw new ForbiddenException("You do not have permission to view this order summary.");
        }

        return order.ToDetailDto();
    }

    private async Task<OrderDetailDto> ExecuteCheckoutCoreAsync(
        string customerId,
        CheckoutRequestDto dto,
        CancellationToken cancellationToken)
    {
        var cart = await _cartRepository.GetByUserIdAsync(customerId, cancellationToken);
        if (cart is null || cart.Items.Count == 0)
        {
            throw new BadRequestException("Your shopping cart is empty.");
        }

        // Validate product availability and stock before creating order
        foreach (var item in cart.Items)
        {
            if (!item.Product.IsActive)
            {
                throw new BadRequestException($"'{item.Product.ProductName}' is no longer available.");
            }

            if (item.Quantity > item.Product.StockQuantity)
            {
                throw new ConflictException(
                    $"Insufficient stock for '{item.Product.ProductName}'. Available: {item.Product.StockQuantity}, requested: {item.Quantity}.");
            }
        }

        var pricing = OrderPricingHelper.BuildCartDto(cart);
        var now = DateTime.UtcNow;

        var isSimulatedFailure = dto.PaymentMethod == PaymentMethod.SimulatedOnline && dto.SimulatePaymentFailure;
        var shouldDeductStock = !isSimulatedFailure;

        if (shouldDeductStock)
        {
            foreach (var item in cart.Items)
            {
                item.Product.StockQuantity -= item.Quantity;
                item.Product.UpdatedDate = now;
            }
        }

        var shippingAddress = new ShippingAddress
        {
            CustomerId = customerId,
            FullName = dto.FullName.Trim(),
            Email = dto.Email.Trim(),
            PhoneNumber = dto.PhoneNumber.Trim(),
            AddressLine1 = dto.AddressLine1.Trim(),
            AddressLine2 = dto.AddressLine2?.Trim(),
            City = dto.City.Trim(),
            State = dto.State.Trim(),
            PostalCode = dto.PostalCode.Trim(),
            Country = dto.Country.Trim(),
            CreatedAt = now
        };
        await _context.ShippingAddresses.AddAsync(shippingAddress, cancellationToken);

        var (orderStatus, paymentStatus, providerName, failureReason) = dto.PaymentMethod switch
        {
            PaymentMethod.CashOnDelivery => (
                OrderStatus.Confirmed,
                PaymentStatus.Pending,
                "CashOnDelivery",
                (string?)null),
            PaymentMethod.SimulatedOnline when isSimulatedFailure => (
                OrderStatus.Pending,
                PaymentStatus.Failed,
                "SimulatedGateway",
                "Simulated payment declined by gateway."),
            _ => (
                OrderStatus.Confirmed,
                PaymentStatus.Successful,
                "SimulatedGateway",
                (string?)null)
        };

        var order = new Order
        {
            OrderNumber = GenerateOrderNumber(),
            CustomerId = customerId,
            OrderDate = now,
            SubTotal = pricing.SubTotal,
            DiscountAmount = pricing.DiscountAmount,
            TaxAmount = pricing.TaxAmount,
            ShippingAmount = pricing.ShippingAmount,
            TotalAmount = pricing.GrandTotal,
            PaymentMethod = dto.PaymentMethod,
            PaymentStatus = paymentStatus,
            OrderStatus = orderStatus,
            ShippingAddress = shippingAddress,
            IdempotencyKey = string.IsNullOrWhiteSpace(dto.IdempotencyKey) ? null : dto.IdempotencyKey.Trim(),
            Notes = dto.Notes?.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        foreach (var item in cart.Items)
        {
            var effectiveUnit = item.Product.DiscountPrice ?? item.Product.Price;
            var discountPerUnit = item.Product.Price - effectiveUnit;
            var lineTotal = Math.Round(effectiveUnit * item.Quantity, 2, MidpointRounding.AwayFromZero);

            order.OrderItems.Add(new OrderItem
            {
                ProductId = item.ProductId,
                ProductNameSnapshot = item.Product.ProductName,
                SkuSnapshot = item.Product.SKU,
                UnitPriceSnapshot = item.Product.Price,
                DiscountPerUnitSnapshot = discountPerUnit,
                Quantity = item.Quantity,
                LineTotal = lineTotal
            });
        }

        order.PaymentTransactions.Add(new PaymentTransaction
        {
            TransactionReference = $"TXN-{now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            PaymentMethod = dto.PaymentMethod,
            PaymentStatus = paymentStatus,
            Amount = pricing.GrandTotal,
            ProviderName = providerName,
            FailureReason = failureReason,
            CreatedAt = now,
            ProcessedAt = paymentStatus == PaymentStatus.Pending ? null : now
        });

        await _context.Orders.AddAsync(order, cancellationToken);

        // Clear cart after order placement
        _context.CartItems.RemoveRange(cart.Items);
        cart.UpdatedAt = now;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Stock changed while placing your order. Please review your cart and try again.");
        }

        var detailed = await _orderRepository.GetDetailedByIdAsync(order.OrderId, cancellationToken);
        return detailed!.ToDetailDto();
    }

    private static string GenerateOrderNumber() =>
        $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
}
