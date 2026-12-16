namespace MyPracticeHub.Models.Entities;

/// <summary>
/// Storefront product with optimistic concurrency token for safe inventory deduction.
/// </summary>
public class Product
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string SKU { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal? DiscountPrice { get; set; }
    public int StockQuantity { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedDate { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// SQL Server rowversion concurrency token preventing overselling under concurrent checkouts.
    /// </summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ProductCategory Category { get; set; } = null!;
    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}
