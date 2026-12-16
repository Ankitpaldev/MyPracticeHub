using MyPracticeHub.Models.DTOs.Ecommerce;
using MyPracticeHub.Models.Entities;

namespace MyPracticeHub.Helpers;

/// <summary>
/// Centralized server-side pricing engine so Cart and Checkout always produce identical totals.
/// Browser-submitted prices or totals are never accepted.
/// </summary>
public static class OrderPricingHelper
{
    public const decimal TaxRate = 0.08m;          // 8% sales tax
    public const decimal FreeShippingThreshold = 100.00m;
    public const decimal StandardShippingFee = 9.99m;

    public static CartDto BuildCartDto(ShoppingCart cart)
    {
        var items = cart.Items
            .OrderBy(i => i.AddedAt)
            .Select(item =>
            {
                var unitPrice = item.Product.Price;
                var discountPrice = item.Product.DiscountPrice;
                var effectiveUnit = discountPrice ?? unitPrice;
                var lineSubTotal = Math.Round(unitPrice * item.Quantity, 2, MidpointRounding.AwayFromZero);
                var lineTotal = Math.Round(effectiveUnit * item.Quantity, 2, MidpointRounding.AwayFromZero);

                return new CartItemDto
                {
                    Id = item.Id,
                    ProductId = item.ProductId,
                    ProductName = item.Product.ProductName,
                    SKU = item.Product.SKU,
                    ImageUrl = string.IsNullOrWhiteSpace(item.Product.ImageUrl)
                        ? "/images/products/keyboard.svg"
                        : item.Product.ImageUrl,
                    UnitPrice = unitPrice,
                    DiscountPrice = discountPrice,
                    EffectiveUnitPrice = effectiveUnit,
                    Quantity = item.Quantity,
                    AvailableStock = item.Product.StockQuantity,
                    LineSubTotal = lineSubTotal,
                    LineTotal = lineTotal
                };
            })
            .ToList();

        var subTotal = items.Sum(i => i.LineSubTotal);
        var discountedTotal = items.Sum(i => i.LineTotal);
        var discountAmount = Math.Round(subTotal - discountedTotal, 2, MidpointRounding.AwayFromZero);
        var shippingAmount = discountedTotal == 0m
            ? 0m
            : (discountedTotal >= FreeShippingThreshold ? 0m : StandardShippingFee);
        var taxAmount = Math.Round(discountedTotal * TaxRate, 2, MidpointRounding.AwayFromZero);
        var grandTotal = Math.Round(discountedTotal + shippingAmount + taxAmount, 2, MidpointRounding.AwayFromZero);

        return new CartDto
        {
            CartId = cart.Id,
            Items = items,
            TotalItems = items.Sum(i => i.Quantity),
            SubTotal = subTotal,
            DiscountAmount = discountAmount,
            TaxAmount = taxAmount,
            ShippingAmount = shippingAmount,
            GrandTotal = grandTotal
        };
    }
}
