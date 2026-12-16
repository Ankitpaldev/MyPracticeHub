using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Models.DTOs.Categories;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Controllers.API;

[Route("api/categories")]
public sealed class CategoriesApiController : BaseApiController
{
    private readonly ICategoryService _categoryService;

    public CategoriesApiController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    /// <summary>
    /// Lists all predefined and custom practice categories along with project counts.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<CategoryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] string? search, [FromQuery] bool? isPredefined, CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetAllAsync(CurrentUserId, IsCurrentUserAdmin, search, isPredefined, cancellationToken);
        return OkResponse(categories, "Categories retrieved.");
    }

    /// <summary>
    /// Gets a single category by ID.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var category = await _categoryService.GetByIdAsync(id, CurrentUserId, IsCurrentUserAdmin, cancellationToken);
        return OkResponse(category, "Category retrieved.");
    }

    /// <summary>
    /// Creates a new custom practice category.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateCategoryDto dto, CancellationToken cancellationToken)
    {
        var created = await _categoryService.CreateAsync(dto, CurrentUserId, cancellationToken);
        return CreatedResponse(nameof(GetById), new { id = created.Id }, created, "Custom category created.");
    }

    /// <summary>
    /// Updates a custom category (or any category for Admin).
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCategoryDto dto, CancellationToken cancellationToken)
    {
        var updated = await _categoryService.UpdateAsync(id, dto, CurrentUserId, IsCurrentUserAdmin, cancellationToken);
        return OkResponse(updated, "Category updated.");
    }

    /// <summary>
    /// Deletes a custom category that has no projects assigned.
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _categoryService.DeleteAsync(id, CurrentUserId, IsCurrentUserAdmin, cancellationToken);
        return OkResponse(new { deletedId = id }, "Category deleted.");
    }
}
