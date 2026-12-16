using Microsoft.EntityFrameworkCore;
using MyPracticeHub.Data;
using MyPracticeHub.Helpers;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Ecommerce;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Repositories.Interfaces;

namespace MyPracticeHub.Repositories.Implementations;

public sealed class ProductRepository : Repository<Product>, IProductRepository
{
    public ProductRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<PagedResult<Product>> GetPagedAsync(
        ProductFilterQueryDto filter,
        CancellationToken cancellationToken = default)
    {
        var query = Context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .AsQueryable();

        if (!filter.IncludeInactive)
        {
            query = query.Where(p => p.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(p =>
                p.ProductName.Contains(term) ||
                p.Description.Contains(term) ||
                p.SKU.Contains(term));
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == filter.CategoryId.Value);
        }

        if (filter.MinPrice.HasValue)
        {
            query = query.Where(p => (p.DiscountPrice ?? p.Price) >= filter.MinPrice.Value);
        }

        if (filter.MaxPrice.HasValue)
        {
            query = query.Where(p => (p.DiscountPrice ?? p.Price) <= filter.MaxPrice.Value);
        }

        if (filter.InStockOnly)
        {
            query = query.Where(p => p.StockQuantity > 0);
        }

        query = ApplySorting(query, filter.SortBy, filter.SortDirection);

        var pageNumber = Math.Max(1, filter.PageNumber);
        var pageSize = Math.Clamp(filter.PageSize, 1, AppConstants.Pagination.MaxPageSize);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Product>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<Product?> GetDetailedByIdAsync(int productId, CancellationToken cancellationToken = default) =>
        await Context.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.ProductId == productId, cancellationToken);

    public async Task<bool> ExistsBySkuAsync(string sku, int? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalized = sku.Trim().ToUpperInvariant();
        var query = Context.Products.AsNoTracking();
        if (excludeId.HasValue)
        {
            query = query.Where(p => p.ProductId != excludeId.Value);
        }

        return await query.AnyAsync(p => p.SKU.ToUpper() == normalized, cancellationToken);
    }

    public Task<bool> HasOrderReferencesAsync(int productId, CancellationToken cancellationToken = default) =>
        Context.OrderItems.AsNoTracking().AnyAsync(oi => oi.ProductId == productId, cancellationToken);

    public async Task<IReadOnlyList<ProductCategory>> GetCategoriesWithCountsAsync(CancellationToken cancellationToken = default) =>
        await Context.ProductCategories
            .AsNoTracking()
            .Include(c => c.Products)
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);

    public Task<ProductCategory?> GetCategoryByIdAsync(int categoryId, CancellationToken cancellationToken = default) =>
        Context.ProductCategories.FirstOrDefaultAsync(c => c.Id == categoryId, cancellationToken);

    private static IQueryable<Product> ApplySorting(IQueryable<Product> query, string sortBy, string sortDirection)
    {
        var isAsc = string.Equals(sortDirection, "asc", StringComparison.OrdinalIgnoreCase);

        return sortBy.ToLowerInvariant() switch
        {
            "name" or "productname" => isAsc ? query.OrderBy(p => p.ProductName) : query.OrderByDescending(p => p.ProductName),
            "price" => isAsc ? query.OrderBy(p => p.DiscountPrice ?? p.Price) : query.OrderByDescending(p => p.DiscountPrice ?? p.Price),
            "stock" or "stockquantity" => isAsc ? query.OrderBy(p => p.StockQuantity) : query.OrderByDescending(p => p.StockQuantity),
            _ => isAsc ? query.OrderBy(p => p.CreatedDate) : query.OrderByDescending(p => p.CreatedDate)
        };
    }
}
