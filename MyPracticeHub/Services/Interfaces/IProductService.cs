using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Ecommerce;

namespace MyPracticeHub.Services.Interfaces;

public interface IProductService
{
    Task<PagedResult<ProductDto>> GetPagedAsync(ProductFilterQueryDto filter, CancellationToken cancellationToken = default);
    Task<ProductDto> GetByIdAsync(int productId, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductCategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<ProductDto> CreateAsync(CreateProductDto dto, CancellationToken cancellationToken = default);
    Task<ProductDto> UpdateAsync(int productId, UpdateProductDto dto, CancellationToken cancellationToken = default);
    Task DeleteAsync(int productId, CancellationToken cancellationToken = default);
}
