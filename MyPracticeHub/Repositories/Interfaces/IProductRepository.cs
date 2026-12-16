using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Ecommerce;
using MyPracticeHub.Models.Entities;

namespace MyPracticeHub.Repositories.Interfaces;

public interface IProductRepository : IRepository<Product>
{
    Task<PagedResult<Product>> GetPagedAsync(ProductFilterQueryDto filter, CancellationToken cancellationToken = default);
    Task<Product?> GetDetailedByIdAsync(int productId, CancellationToken cancellationToken = default);
    Task<bool> ExistsBySkuAsync(string sku, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> HasOrderReferencesAsync(int productId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductCategory>> GetCategoriesWithCountsAsync(CancellationToken cancellationToken = default);
    Task<ProductCategory?> GetCategoryByIdAsync(int categoryId, CancellationToken cancellationToken = default);
}
