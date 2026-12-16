namespace MyPracticeHub.Models.DTOs.Ecommerce;

public sealed class CartDto
{
    public int CartId { get; set; }
    public IReadOnlyList<CartItemDto> Items { get; set; } = Array.Empty<CartItemDto>();
    public int TotalItems { get; set; }
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal ShippingAmount { get; set; }
    public decimal GrandTotal { get; set; }
}

public sealed class CartItemDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = "/images/products/keyboard.svg";
    public decimal UnitPrice { get; set; }
    public decimal? DiscountPrice { get; set; }
    public decimal EffectiveUnitPrice { get; set; }
    public int Quantity { get; set; }
    public int AvailableStock { get; set; }
    public decimal LineSubTotal { get; set; }
    public decimal LineTotal { get; set; }
}

public sealed class AddToCartDto
{
    public int ProductId { get; set; }
    public int Quantity { get; set; } = 1;
}

public sealed class UpdateCartItemDto
{
    public int Quantity { get; set; }
}
