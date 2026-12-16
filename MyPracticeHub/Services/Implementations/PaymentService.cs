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

public sealed class PaymentService : IPaymentService
{
    private readonly ApplicationDbContext _context;
    private readonly IOrderRepository _orderRepository;

    public PaymentService(ApplicationDbContext context, IOrderRepository orderRepository)
    {
        _context = context;
        _orderRepository = orderRepository;
    }

    public async Task<PaymentTransactionDto> InitiatePaymentAsync(
        InitiatePaymentDto dto,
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
                var res = await InitiatePaymentCoreAsync(dto, userId, isAdmin, cancellationToken);
                await tx.CommitAsync(cancellationToken);
                return res;
            });
        }

        return await InitiatePaymentCoreAsync(dto, userId, isAdmin, cancellationToken);
    }

    public async Task<PaymentTransactionDto> GetByIdAsync(
        int transactionId,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var txn = await _orderRepository.GetTransactionByIdAsync(transactionId, cancellationToken)
            ?? throw new NotFoundException($"Payment transaction with ID {transactionId} was not found.");

        if (!isAdmin && txn.Order.CustomerId != userId)
        {
            throw new ForbiddenException("You do not have permission to access this transaction.");
        }

        return txn.ToDto();
    }

    public async Task<IReadOnlyList<PaymentTransactionDto>> GetByOrderIdAsync(
        int orderId,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetDetailedByIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException($"Order with ID {orderId} was not found.");

        if (!isAdmin && order.CustomerId != userId)
        {
            throw new ForbiddenException("You do not have permission to access transactions for this order.");
        }

        var transactions = await _orderRepository.GetTransactionsByOrderIdAsync(orderId, cancellationToken);
        return transactions.Select(t => t.ToDto(order.OrderNumber)).ToList();
    }

    private async Task<PaymentTransactionDto> InitiatePaymentCoreAsync(
        InitiatePaymentDto dto,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetDetailedByIdAsync(dto.OrderId, cancellationToken)
            ?? throw new NotFoundException($"Order with ID {dto.OrderId} was not found.");

        if (!isAdmin && order.CustomerId != userId)
        {
            throw new ForbiddenException("You do not have permission to pay for this order.");
        }

        if (order.OrderStatus is OrderStatus.Cancelled or OrderStatus.Returned)
        {
            throw new BadRequestException($"Order '{order.OrderNumber}' is {order.OrderStatus} and cannot accept payments.");
        }

        if (order.PaymentStatus == PaymentStatus.Successful)
        {
            throw new ConflictException($"Order '{order.OrderNumber}' has already been paid.");
        }

        if (order.PaymentStatus == PaymentStatus.Refunded)
        {
            throw new BadRequestException($"Order '{order.OrderNumber}' has been refunded.");
        }

        var now = DateTime.UtcNow;

        if (!dto.SimulateSuccess)
        {
            var failedTxn = new PaymentTransaction
            {
                OrderId = order.OrderId,
                TransactionReference = $"TXN-{now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
                PaymentMethod = PaymentMethod.SimulatedOnline,
                PaymentStatus = PaymentStatus.Failed,
                Amount = order.TotalAmount,
                ProviderName = "SimulatedGateway",
                FailureReason = "Simulated payment declined by gateway.",
                CreatedAt = now,
                ProcessedAt = now
            };

            order.PaymentMethod = PaymentMethod.SimulatedOnline;
            order.PaymentStatus = PaymentStatus.Failed;
            order.UpdatedAt = now;

            await _context.PaymentTransactions.AddAsync(failedTxn, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return failedTxn.ToDto(order.OrderNumber);
        }

        // Deduct inventory ONLY if it wasn't already deducted (e.g., when switching from COD, stock was already deducted).
        var stockAlreadyDeducted = order.PaymentMethod == PaymentMethod.CashOnDelivery;
        if (!stockAlreadyDeducted)
        {
            var productIds = order.OrderItems.Select(i => i.ProductId).Distinct().ToList();
            var products = await _context.Products
                .Where(p => productIds.Contains(p.ProductId))
                .ToDictionaryAsync(p => p.ProductId, cancellationToken);

            foreach (var item in order.OrderItems)
            {
                if (!products.TryGetValue(item.ProductId, out var product) || !product.IsActive)
                {
                    throw new BadRequestException($"Product '{item.ProductNameSnapshot}' is no longer available.");
                }

                if (product.StockQuantity < item.Quantity)
                {
                    throw new ConflictException(
                        $"Insufficient stock for '{product.ProductName}'. Available: {product.StockQuantity}, required: {item.Quantity}.");
                }

                product.StockQuantity -= item.Quantity;
                product.UpdatedDate = now;
            }
        }

        var successTxn = new PaymentTransaction
        {
            OrderId = order.OrderId,
            TransactionReference = $"TXN-{now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            PaymentMethod = PaymentMethod.SimulatedOnline,
            PaymentStatus = PaymentStatus.Successful,
            Amount = order.TotalAmount,
            ProviderName = "SimulatedGateway",
            CreatedAt = now,
            ProcessedAt = now
        };

        order.PaymentMethod = PaymentMethod.SimulatedOnline;
        order.PaymentStatus = PaymentStatus.Successful;
        if (order.OrderStatus == OrderStatus.Pending)
        {
            order.OrderStatus = OrderStatus.Confirmed;
        }
        order.UpdatedAt = now;

        await _context.PaymentTransactions.AddAsync(successTxn, cancellationToken);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Inventory changed while processing payment. Please try again.");
        }

        return successTxn.ToDto(order.OrderNumber);
    }
}
