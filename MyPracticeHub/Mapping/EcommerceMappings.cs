using MyPracticeHub.Models.DTOs.Ecommerce;
using MyPracticeHub.Models.Entities;

namespace MyPracticeHub.Mapping;

public static class EcommerceMappings
{
    public static ProductCategoryDto ToDto(this ProductCategory entity) =>
        new()
        {
            Id = entity.Id,
            Name = entity.Name,
            Slug = entity.Slug,
            Description = entity.Description,
            ProductCount = entity.Products.Count(p => p.IsActive)
        };

    public static ProductDto ToDto(this Product entity) =>
        new()
        {
            ProductId = entity.ProductId,
            ProductName = entity.ProductName,
            Description = entity.Description,
            CategoryId = entity.CategoryId,
            CategoryName = entity.Category?.Name ?? string.Empty,
            SKU = entity.SKU,
            Price = entity.Price,
            DiscountPrice = entity.DiscountPrice,
            StockQuantity = entity.StockQuantity,
            ImageUrl = string.IsNullOrWhiteSpace(entity.ImageUrl) ? "/images/products/keyboard.svg" : entity.ImageUrl,
            IsActive = entity.IsActive,
            CreatedDate = entity.CreatedDate
        };

    public static OrderListItemDto ToListItemDto(this Order entity) =>
        new()
        {
            OrderId = entity.OrderId,
            OrderNumber = entity.OrderNumber,
            CustomerId = entity.CustomerId,
            CustomerName = entity.Customer?.FullName ?? entity.ShippingAddress?.FullName ?? "Customer",
            CustomerEmail = entity.Customer?.Email ?? entity.ShippingAddress?.Email ?? string.Empty,
            OrderDate = entity.OrderDate,
            ItemCount = entity.OrderItems.Sum(i => i.Quantity),
            TotalAmount = entity.TotalAmount,
            PaymentMethod = entity.PaymentMethod,
            PaymentStatus = entity.PaymentStatus,
            OrderStatus = entity.OrderStatus
        };

    public static OrderDetailDto ToDetailDto(this Order entity) =>
        new()
        {
            OrderId = entity.OrderId,
            OrderNumber = entity.OrderNumber,
            CustomerId = entity.CustomerId,
            CustomerName = entity.Customer?.FullName ?? entity.ShippingAddress?.FullName ?? "Customer",
            CustomerEmail = entity.Customer?.Email ?? entity.ShippingAddress?.Email ?? string.Empty,
            OrderDate = entity.OrderDate,
            SubTotal = entity.SubTotal,
            DiscountAmount = entity.DiscountAmount,
            TaxAmount = entity.TaxAmount,
            ShippingAmount = entity.ShippingAmount,
            TotalAmount = entity.TotalAmount,
            PaymentMethod = entity.PaymentMethod,
            PaymentStatus = entity.PaymentStatus,
            OrderStatus = entity.OrderStatus,
            Notes = entity.Notes,
            ShippingAddress = entity.ShippingAddress?.ToDto() ?? new ShippingAddressDto(),
            Items = entity.OrderItems.Select(i => i.ToDto()).ToList(),
            Transactions = entity.PaymentTransactions
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => t.ToDto(entity.OrderNumber))
                .ToList()
        };

    public static ShippingAddressDto ToDto(this ShippingAddress entity) =>
        new()
        {
            Id = entity.Id,
            FullName = entity.FullName,
            Email = entity.Email,
            PhoneNumber = entity.PhoneNumber,
            AddressLine1 = entity.AddressLine1,
            AddressLine2 = entity.AddressLine2,
            City = entity.City,
            State = entity.State,
            PostalCode = entity.PostalCode,
            Country = entity.Country
        };

    public static OrderItemDto ToDto(this OrderItem entity) =>
        new()
        {
            Id = entity.Id,
            ProductId = entity.ProductId,
            ProductNameSnapshot = entity.ProductNameSnapshot,
            SkuSnapshot = entity.SkuSnapshot,
            UnitPriceSnapshot = entity.UnitPriceSnapshot,
            DiscountPerUnitSnapshot = entity.DiscountPerUnitSnapshot,
            Quantity = entity.Quantity,
            LineTotal = entity.LineTotal
        };

    public static PaymentTransactionDto ToDto(this PaymentTransaction entity, string? orderNumber = null) =>
        new()
        {
            Id = entity.Id,
            OrderId = entity.OrderId,
            OrderNumber = orderNumber ?? entity.Order?.OrderNumber ?? string.Empty,
            TransactionReference = entity.TransactionReference,
            PaymentMethod = entity.PaymentMethod,
            PaymentStatus = entity.PaymentStatus,
            Amount = entity.Amount,
            ProviderName = entity.ProviderName,
            FailureReason = entity.FailureReason,
            CreatedAt = entity.CreatedAt,
            ProcessedAt = entity.ProcessedAt
        };
}
