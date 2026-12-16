using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Ecommerce;

namespace MyPracticeHub.Models.ViewModels.Ecommerce;

public sealed class ProductListViewModel
{
    public PagedResult<ProductDto> Products { get; set; } = new();
    public IReadOnlyList<ProductCategoryDto> Categories { get; set; } = Array.Empty<ProductCategoryDto>();
    public ProductFilterQueryDto Filter { get; set; } = new();
    public int CartItemCount { get; set; }
}

public sealed class ProductDetailViewModel
{
    public ProductDto Product { get; set; } = null!;
    public IReadOnlyList<ProductDto> RelatedProducts { get; set; } = Array.Empty<ProductDto>();
    public int CartItemCount { get; set; }
}

public sealed class CartViewModel
{
    public CartDto Cart { get; set; } = new();
}

public sealed class CheckoutViewModel
{
    public CartDto Cart { get; set; } = new();
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = Guid.NewGuid().ToString("N");
}

public sealed class OrderDetailsViewModel
{
    public OrderDetailDto Order { get; set; } = null!;
    public bool IsAdminView { get; set; }
}
