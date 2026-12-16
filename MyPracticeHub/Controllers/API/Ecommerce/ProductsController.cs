using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Helpers;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Ecommerce;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Controllers.API.Ecommerce;

[Route("api/products")]
public sealed class ProductsController : EcommerceApiBaseController
{
    private readonly IProductService _productService;
    private readonly IAntiforgery _antiforgery;

    public ProductsController(IProductService productService, IAntiforgery antiforgery)
    {
        _productService = productService;
        _antiforgery = antiforgery;
    }

    /// <summary>
    /// Retrieves a paginated, searchable, filterable, and sortable catalog of products.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ProductDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] ProductFilterQueryDto filter, CancellationToken cancellationToken)
    {
        // Only Admins may request inactive products.
        if (filter.IncludeInactive && !IsCurrentUserAdmin)
        {
            filter.IncludeInactive = false;
        }

        var result = await _productService.GetPagedAsync(filter, cancellationToken);
        return OkResponse(result, "Products retrieved.");
    }

    /// <summary>
    /// Retrieves all active E-Commerce product categories with active product counts.
    /// </summary>
    [HttpGet("categories")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ProductCategoryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
    {
        var categories = await _productService.GetCategoriesAsync(cancellationToken);
        return OkResponse(categories, "Product categories retrieved.");
    }

    /// <summary>
    /// Retrieves details for a single product.
    /// </summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<ProductDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var product = await _productService.GetByIdAsync(id, IsCurrentUserAdmin, cancellationToken);
        return OkResponse(product, "Product retrieved.");
    }

    /// <summary>
    /// Creates a new catalog product (Admin only).
    /// </summary>
    [HttpPost]
    [Authorize(AuthenticationSchemes = "Identity.Application,Bearer", Roles = AppConstants.Roles.Admin)]
    [ProducesResponseType(typeof(ApiResponse<ProductDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateProductDto dto, CancellationToken cancellationToken)
    {
        if (!await ValidateCookieAntiforgeryAsync(_antiforgery))
            return AntiforgeryBadRequest();

        var created = await _productService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(
            nameof(GetById),
            new { id = created.ProductId },
            ApiResponse<ProductDto>.Ok(created, "Product created successfully."));
    }

    /// <summary>
    /// Updates an existing catalog product (Admin only).
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(AuthenticationSchemes = "Identity.Application,Bearer", Roles = AppConstants.Roles.Admin)]
    [ProducesResponseType(typeof(ApiResponse<ProductDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductDto dto, CancellationToken cancellationToken)
    {
        if (!await ValidateCookieAntiforgeryAsync(_antiforgery))
            return AntiforgeryBadRequest();

        var updated = await _productService.UpdateAsync(id, dto, cancellationToken);
        return OkResponse(updated, "Product updated successfully.");
    }

    /// <summary>
    /// Deletes a catalog product (Admin only).
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(AuthenticationSchemes = "Identity.Application,Bearer", Roles = AppConstants.Roles.Admin)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        if (!await ValidateCookieAntiforgeryAsync(_antiforgery))
            return AntiforgeryBadRequest();

        await _productService.DeleteAsync(id, cancellationToken);
        return OkResponse(new { deletedId = id }, "Product deleted successfully.");
    }
}
