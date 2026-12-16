using MyPracticeHub.Helpers;

namespace MyPracticeHub.Models.DTOs.Ecommerce;

public sealed class ProductFilterQueryDto
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool InStockOnly { get; set; }
    public bool IncludeInactive { get; set; }
    public string SortBy { get; set; } = "CreatedDate";
    public string SortDirection { get; set; } = "desc";
    public int PageNumber { get; set; } = AppConstants.Pagination.DefaultPageNumber;
    public int PageSize { get; set; } = 12;
}

public sealed class ProductCategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int ProductCount { get; set; }
}

public sealed class ProductDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal? DiscountPrice { get; set; }
    public decimal EffectivePrice => DiscountPrice ?? Price;
    public int DiscountPercentage => DiscountPrice.HasValue && Price > 0
        ? (int)Math.Round((Price - DiscountPrice.Value) * 100m / Price)
        : 0;
    public int StockQuantity { get; set; }
    public string ImageUrl { get; set; } = "/images/products/keyboard.svg";
    public bool IsActive { get; set; }
    public DateTime CreatedDate { get; set; }
}

public sealed class CreateProductDto
{
    public string ProductName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string SKU { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal? DiscountPrice { get; set; }
    public int StockQuantity { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class UpdateProductDto
{
    public string ProductName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string SKU { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal? DiscountPrice { get; set; }
    public int StockQuantity { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
}
