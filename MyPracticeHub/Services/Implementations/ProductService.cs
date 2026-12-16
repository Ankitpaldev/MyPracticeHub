using MyPracticeHub.Helpers;
using MyPracticeHub.Mapping;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Ecommerce;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Repositories.Interfaces;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Services.Implementations;

public sealed class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;

    public ProductService(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<PagedResult<ProductDto>> GetPagedAsync(
        ProductFilterQueryDto filter,
        CancellationToken cancellationToken = default)
    {
        var paged = await _productRepository.GetPagedAsync(filter, cancellationToken);
        return new PagedResult<ProductDto>
        {
            Items = paged.Items.Select(p => p.ToDto()).ToList(),
            PageNumber = paged.PageNumber,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };
    }

    public async Task<ProductDto> GetByIdAsync(
        int productId,
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetDetailedByIdAsync(productId, cancellationToken)
            ?? throw new NotFoundException($"Product with ID {productId} was not found.");

        if (!includeInactive && !product.IsActive)
        {
            throw new NotFoundException($"Product with ID {productId} is currently unavailable.");
        }

        return product.ToDto();
    }

    public async Task<IReadOnlyList<ProductCategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _productRepository.GetCategoriesWithCountsAsync(cancellationToken);
        return categories.Select(c => c.ToDto()).ToList();
    }

    public async Task<ProductDto> CreateAsync(CreateProductDto dto, CancellationToken cancellationToken = default)
    {
        var category = await _productRepository.GetCategoryByIdAsync(dto.CategoryId, cancellationToken)
            ?? throw new NotFoundException($"Product category with ID {dto.CategoryId} was not found.");

        var sku = dto.SKU.Trim().ToUpperInvariant();
        if (await _productRepository.ExistsBySkuAsync(sku, null, cancellationToken))
        {
            throw new ConflictException($"A product with SKU '{sku}' already exists.");
        }

        var now = DateTime.UtcNow;
        var product = new Product
        {
            ProductName = dto.ProductName.Trim(),
            Description = dto.Description.Trim(),
            CategoryId = category.Id,
            SKU = sku,
            Price = dto.Price,
            DiscountPrice = dto.DiscountPrice,
            StockQuantity = dto.StockQuantity,
            ImageUrl = string.IsNullOrWhiteSpace(dto.ImageUrl) ? "/images/products/keyboard.svg" : dto.ImageUrl.Trim(),
            IsActive = dto.IsActive,
            CreatedDate = now,
            UpdatedDate = now
        };

        await _productRepository.AddAsync(product, cancellationToken);
        await _productRepository.SaveChangesAsync(cancellationToken);

        var created = await _productRepository.GetDetailedByIdAsync(product.ProductId, cancellationToken);
        return created!.ToDto();
    }

    public async Task<ProductDto> UpdateAsync(int productId, UpdateProductDto dto, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetDetailedByIdAsync(productId, cancellationToken)
            ?? throw new NotFoundException($"Product with ID {productId} was not found.");

        var category = await _productRepository.GetCategoryByIdAsync(dto.CategoryId, cancellationToken)
            ?? throw new NotFoundException($"Product category with ID {dto.CategoryId} was not found.");

        var sku = dto.SKU.Trim().ToUpperInvariant();
        if (await _productRepository.ExistsBySkuAsync(sku, productId, cancellationToken))
        {
            throw new ConflictException($"Another product with SKU '{sku}' already exists.");
        }

        product.ProductName = dto.ProductName.Trim();
        product.Description = dto.Description.Trim();
        product.CategoryId = category.Id;
        product.SKU = sku;
        product.Price = dto.Price;
        product.DiscountPrice = dto.DiscountPrice;
        product.StockQuantity = dto.StockQuantity;
        product.ImageUrl = string.IsNullOrWhiteSpace(dto.ImageUrl) ? product.ImageUrl : dto.ImageUrl.Trim();
        product.IsActive = dto.IsActive;
        product.UpdatedDate = DateTime.UtcNow;

        _productRepository.Update(product);
        await _productRepository.SaveChangesAsync(cancellationToken);

        var updated = await _productRepository.GetDetailedByIdAsync(product.ProductId, cancellationToken);
        return updated!.ToDto();
    }

    public async Task DeleteAsync(int productId, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetDetailedByIdAsync(productId, cancellationToken)
            ?? throw new NotFoundException($"Product with ID {productId} was not found.");

        if (await _productRepository.HasOrderReferencesAsync(productId, cancellationToken))
        {
            throw new ConflictException("Cannot permanently delete a product that appears in existing orders. Set its status to Inactive instead.");
        }

        _productRepository.Remove(product);
        await _productRepository.SaveChangesAsync(cancellationToken);
    }
}
