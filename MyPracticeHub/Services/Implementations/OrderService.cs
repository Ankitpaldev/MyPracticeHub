using Microsoft.EntityFrameworkCore;
using MyPracticeHub.Data;
using MyPracticeHub.Helpers;
using MyPracticeHub.Mapping;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Ecommerce;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Models.Enums;
using MyPracticeHub.Repositories.Interfaces;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Services.Implementations;

public sealed class OrderService : IOrderService
{
    private readonly ApplicationDbContext _context;
    private readonly IOrderRepository _orderRepository;

    public OrderService(ApplicationDbContext context, IOrderRepository orderRepository)
    {
        _context = context;
        _orderRepository = orderRepository;
    }

    public async Task<PagedResult<OrderListItemDto>> GetPagedAsync(
        string userId,
        bool isAdmin,
        OrderFilterQueryDto filter,
        CancellationToken cancellationToken = default)
    {
        var paged = await _orderRepository.GetPagedAsync(userId, isAdmin, filter, cancellationToken);
        return new PagedResult<OrderListItemDto>
        {
            Items = paged.Items.Select(o => o.ToListItemDto()).ToList(),
            PageNumber = paged.PageNumber,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };
    }

    public async Task<OrderDetailDto> GetByIdAsync(
        int orderId,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetDetailedByIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException($"Order with ID {orderId} was not found.");

        if (!isAdmin && order.CustomerId != userId)
        {
            throw new ForbiddenException("You do not have permission to access this order.");
        }

        return order.ToDetailDto();
    }

    public async Task<OrderDetailDto> UpdateStatusAsync(
        int orderId,
        UpdateOrderStatusDto dto,
        CancellationToken cancellationToken = default)
    {
        if (_context.Database.IsRelational())
        {
            var strategy = _context.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);
                var res = await UpdateStatusCoreAsync(orderId, dto, cancellationToken);
                await tx.CommitAsync(cancellationToken);
                return res;
            });
        }

        return await UpdateStatusCoreAsync(orderId, dto, cancellationToken);
    }

    public async Task<OrderDetailDto> CancelOrderAsync(
        int orderId,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        if (_context.Database.IsRelational())
        {
            var strategy = _context.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);
                var res = await CancelOrderCoreAsync(orderId, userId, isAdmin, cancellationToken);
                await tx.CommitAsync(cancellationToken);
                return res;
            });
        }

        return await CancelOrderCoreAsync(orderId, userId, isAdmin, cancellationToken);
    }

    public Task<AdminEcommerceDashboardDto> GetAdminDashboardAsync(CancellationToken cancellationToken = default) =>
        _orderRepository.GetAdminDashboardAsync(cancellationToken);

    private async Task<OrderDetailDto> UpdateStatusCoreAsync(
        int orderId,
        UpdateOrderStatusDto dto,
        CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetDetailedByIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException($"Order with ID {orderId} was not found.");

        if (order.OrderStatus is OrderStatus.Cancelled or OrderStatus.Returned)
        {
            throw new BadRequestException($"Order '{order.OrderNumber}' is already {order.OrderStatus} and cannot be moved to {dto.OrderStatus}.");
        }

        if (order.OrderStatus == dto.OrderStatus)
            return order.ToDetailDto();

        var now = DateTime.UtcNow;

        if (dto.OrderStatus is OrderStatus.Cancelled or OrderStatus.Returned)
        {
            await RestoreInventoryAndRefundIfNeededAsync(order, now, cancellationToken);
        }
        else if (dto.OrderStatus == OrderStatus.Delivered && order.PaymentMethod == PaymentMethod.CashOnDelivery && order.PaymentStatus == PaymentStatus.Pending)
        {
            order.PaymentStatus = PaymentStatus.Successful;
            order.PaymentTransactions.Add(new PaymentTransaction
            {
                OrderId = order.OrderId,
                TransactionReference = $"TXN-{now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
                PaymentMethod = PaymentMethod.CashOnDelivery,
                PaymentStatus = PaymentStatus.Successful,
                Amount = order.TotalAmount,
                ProviderName = "CashOnDelivery",
                CreatedAt = now,
                ProcessedAt = now
            });
        }

        order.OrderStatus = dto.OrderStatus;
        order.UpdatedAt = now;
        await _context.SaveChangesAsync(cancellationToken);

        var updated = await _orderRepository.GetDetailedByIdAsync(orderId, cancellationToken);
        return updated!.ToDetailDto();
    }

    private async Task<OrderDetailDto> CancelOrderCoreAsync(
        int orderId,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetDetailedByIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException($"Order with ID {orderId} was not found.");

        if (!isAdmin && order.CustomerId != userId)
        {
            throw new ForbiddenException("You do not have permission to cancel this order.");
        }

        if (order.OrderStatus is not (OrderStatus.Pending or OrderStatus.Confirmed or OrderStatus.Processing))
        {
            throw new BadRequestException($"Order '{order.OrderNumber}' cannot be cancelled because its status is {order.OrderStatus}.");
        }

        var now = DateTime.UtcNow;
        await RestoreInventoryAndRefundIfNeededAsync(order, now, cancellationToken);

        order.OrderStatus = OrderStatus.Cancelled;
        order.UpdatedAt = now;

        await _context.SaveChangesAsync(cancellationToken);

        var updated = await _orderRepository.GetDetailedByIdAsync(orderId, cancellationToken);
        return updated!.ToDetailDto();
    }

    private async Task RestoreInventoryAndRefundIfNeededAsync(
        Order order,
        DateTime now,
        CancellationToken cancellationToken)
    {
        // Stock was deducted when COD was placed or when Online payment succeeded.
        var stockWasDeducted =
            order.PaymentMethod == PaymentMethod.CashOnDelivery ||
            order.PaymentStatus == PaymentStatus.Successful;

        if (stockWasDeducted)
        {
            var productIds = order.OrderItems.Select(i => i.ProductId).Distinct().ToList();
            var products = await _context.Products
                .Where(p => productIds.Contains(p.ProductId))
                .ToDictionaryAsync(p => p.ProductId, cancellationToken);

            foreach (var item in order.OrderItems)
            {
                if (products.TryGetValue(item.ProductId, out var product))
                {
                    product.StockQuantity += item.Quantity;
                    product.UpdatedDate = now;
                }
            }
        }

        if (order.PaymentStatus == PaymentStatus.Successful)
        {
            order.PaymentStatus = PaymentStatus.Refunded;
            order.PaymentTransactions.Add(new PaymentTransaction
            {
                OrderId = order.OrderId,
                TransactionReference = $"REF-{now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
                PaymentMethod = order.PaymentMethod,
                PaymentStatus = PaymentStatus.Refunded,
                Amount = order.TotalAmount,
                ProviderName = order.PaymentMethod == PaymentMethod.CashOnDelivery ? "CashOnDelivery" : "SimulatedGateway",
                CreatedAt = now,
                ProcessedAt = now
            });
        }
    }
}
