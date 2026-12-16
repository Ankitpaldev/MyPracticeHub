using Microsoft.EntityFrameworkCore;
using MyPracticeHub.Data;
using MyPracticeHub.Helpers;
using MyPracticeHub.Mapping;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Ecommerce;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Models.Enums;
using MyPracticeHub.Repositories.Interfaces;

namespace MyPracticeHub.Repositories.Implementations;

public sealed class OrderRepository : Repository<Order>, IOrderRepository
{
    public OrderRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<PagedResult<Order>> GetPagedAsync(
        string? customerId,
        bool includeAllUsers,
        OrderFilterQueryDto filter,
        CancellationToken cancellationToken = default)
    {
        var query = Context.Orders
            .AsNoTracking()
            .AsSplitQuery()
            .Include(o => o.Customer)
            .Include(o => o.ShippingAddress)
            .Include(o => o.OrderItems)
            .AsQueryable();

        if (!includeAllUsers && !string.IsNullOrEmpty(customerId))
        {
            query = query.Where(o => o.CustomerId == customerId);
        }

        if (!string.IsNullOrWhiteSpace(filter.OrderNumber))
        {
            var term = filter.OrderNumber.Trim();
            query = query.Where(o =>
                o.OrderNumber.Contains(term) ||
                o.Customer.FullName.Contains(term) ||
                (o.Customer.Email != null && o.Customer.Email.Contains(term)));
        }

        if (filter.OrderStatus.HasValue)
        {
            query = query.Where(o => o.OrderStatus == filter.OrderStatus.Value);
        }

        if (filter.FromDate.HasValue)
        {
            var from = filter.FromDate.Value.Date;
            query = query.Where(o => o.OrderDate >= from);
        }

        if (filter.ToDate.HasValue)
        {
            var toExclusive = filter.ToDate.Value.Date.AddDays(1);
            query = query.Where(o => o.OrderDate < toExclusive);
        }

        query = query.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.OrderId);

        var pageNumber = Math.Max(1, filter.PageNumber);
        var pageSize = Math.Clamp(filter.PageSize, 1, AppConstants.Pagination.MaxPageSize);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Order>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<Order?> GetDetailedByIdAsync(int orderId, CancellationToken cancellationToken = default) =>
        await Context.Orders
            .AsSplitQuery()
            .Include(o => o.Customer)
            .Include(o => o.ShippingAddress)
            .Include(o => o.OrderItems)
            .Include(o => o.PaymentTransactions)
            .FirstOrDefaultAsync(o => o.OrderId == orderId, cancellationToken);

    public async Task<Order?> GetByIdempotencyKeyAsync(string customerId, string idempotencyKey, CancellationToken cancellationToken = default) =>
        await Context.Orders
            .AsSplitQuery()
            .Include(o => o.Customer)
            .Include(o => o.ShippingAddress)
            .Include(o => o.OrderItems)
            .Include(o => o.PaymentTransactions)
            .FirstOrDefaultAsync(o => o.CustomerId == customerId && o.IdempotencyKey == idempotencyKey, cancellationToken);

    public async Task<PaymentTransaction?> GetTransactionByIdAsync(int transactionId, CancellationToken cancellationToken = default) =>
        await Context.PaymentTransactions
            .AsNoTracking()
            .Include(pt => pt.Order)
            .FirstOrDefaultAsync(pt => pt.Id == transactionId, cancellationToken);

    public async Task<IReadOnlyList<PaymentTransaction>> GetTransactionsByOrderIdAsync(int orderId, CancellationToken cancellationToken = default) =>
        await Context.PaymentTransactions
            .AsNoTracking()
            .Include(pt => pt.Order)
            .Where(pt => pt.OrderId == orderId)
            .OrderByDescending(pt => pt.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<AdminEcommerceDashboardDto> GetAdminDashboardAsync(CancellationToken cancellationToken = default)
    {
        var totalProducts = await Context.Products.CountAsync(cancellationToken);
        var totalOrders = await Context.Orders.CountAsync(cancellationToken);
        var totalCustomers = await Context.Orders
            .Select(o => o.CustomerId)
            .Distinct()
            .CountAsync(cancellationToken);

        var revenue = await Context.Orders
            .Where(o => o.OrderStatus != OrderStatus.Cancelled && o.OrderStatus != OrderStatus.Returned && o.PaymentStatus == PaymentStatus.Successful)
            .SumAsync(o => (decimal?)o.TotalAmount, cancellationToken) ?? 0m;

        var pendingOrders = await Context.Orders.CountAsync(o => o.OrderStatus == OrderStatus.Pending, cancellationToken);
        var processingOrders = await Context.Orders.CountAsync(o => o.OrderStatus == OrderStatus.Processing || o.OrderStatus == OrderStatus.Confirmed, cancellationToken);
        var deliveredOrders = await Context.Orders.CountAsync(o => o.OrderStatus == OrderStatus.Delivered, cancellationToken);

        var lowStockProducts = await Context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive && p.StockQuantity <= 5)
            .OrderBy(p => p.StockQuantity)
            .Take(8)
            .ToListAsync(cancellationToken);

        var recentOrders = await Context.Orders
            .AsNoTracking()
            .AsSplitQuery()
            .Include(o => o.Customer)
            .Include(o => o.ShippingAddress)
            .Include(o => o.OrderItems)
            .OrderByDescending(o => o.OrderDate)
            .Take(8)
            .ToListAsync(cancellationToken);

        var recentTransactions = await Context.PaymentTransactions
            .AsNoTracking()
            .Include(pt => pt.Order)
            .OrderByDescending(pt => pt.CreatedAt)
            .Take(8)
            .ToListAsync(cancellationToken);

        return new AdminEcommerceDashboardDto
        {
            TotalProducts = totalProducts,
            TotalOrders = totalOrders,
            TotalCustomers = totalCustomers,
            TotalRevenue = revenue,
            PendingOrders = pendingOrders,
            ProcessingOrders = processingOrders,
            DeliveredOrders = deliveredOrders,
            LowStockProducts = lowStockProducts.Select(p => p.ToDto()).ToList(),
            RecentOrders = recentOrders.Select(o => o.ToListItemDto()).ToList(),
            RecentTransactions = recentTransactions.Select(t => t.ToDto()).ToList()
        };
    }
}
