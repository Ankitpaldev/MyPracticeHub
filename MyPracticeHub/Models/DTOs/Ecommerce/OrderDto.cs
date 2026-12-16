using MyPracticeHub.Helpers;
using MyPracticeHub.Models.Enums;

namespace MyPracticeHub.Models.DTOs.Ecommerce;

public sealed class OrderFilterQueryDto
{
    public string? OrderNumber { get; set; }
    public OrderStatus? OrderStatus { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int PageNumber { get; set; } = AppConstants.Pagination.DefaultPageNumber;
    public int PageSize { get; set; } = AppConstants.Pagination.DefaultPageSize;
}

public sealed class OrderListItemDto
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public int ItemCount { get; set; }
    public decimal TotalAmount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public OrderStatus OrderStatus { get; set; }
    public string PaymentStatusLabel => PaymentStatus.ToString();
    public string OrderStatusLabel => OrderStatus.ToString();
    public bool CanCancel => OrderStatus is OrderStatus.Pending or OrderStatus.Confirmed or OrderStatus.Processing;
}

public sealed class OrderDetailDto
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal ShippingAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public OrderStatus OrderStatus { get; set; }
    public string? Notes { get; set; }
    public bool CanCancel => OrderStatus is OrderStatus.Pending or OrderStatus.Confirmed or OrderStatus.Processing;
    public ShippingAddressDto ShippingAddress { get; set; } = null!;
    public IReadOnlyList<OrderItemDto> Items { get; set; } = Array.Empty<OrderItemDto>();
    public IReadOnlyList<PaymentTransactionDto> Transactions { get; set; } = Array.Empty<PaymentTransactionDto>();
}

public sealed class ShippingAddressDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
}

public sealed class OrderItemDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductNameSnapshot { get; set; } = string.Empty;
    public string SkuSnapshot { get; set; } = string.Empty;
    public decimal UnitPriceSnapshot { get; set; }
    public decimal DiscountPerUnitSnapshot { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
}

public sealed class UpdateOrderStatusDto
{
    public OrderStatus OrderStatus { get; set; }
}

public sealed class AdminEcommerceDashboardDto
{
    public int TotalProducts { get; set; }
    public int TotalOrders { get; set; }
    public int TotalCustomers { get; set; }
    public decimal TotalRevenue { get; set; }
    public int PendingOrders { get; set; }
    public int ProcessingOrders { get; set; }
    public int DeliveredOrders { get; set; }
    public IReadOnlyList<ProductDto> LowStockProducts { get; set; } = Array.Empty<ProductDto>();
    public IReadOnlyList<OrderListItemDto> RecentOrders { get; set; } = Array.Empty<OrderListItemDto>();
    public IReadOnlyList<PaymentTransactionDto> RecentTransactions { get; set; } = Array.Empty<PaymentTransactionDto>();
}
