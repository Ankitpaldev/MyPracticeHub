using MyPracticeHub.Models.DTOs.Categories;

namespace MyPracticeHub.Services.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(string? userId, bool isAdmin, string? search = null, bool? isPredefined = null, CancellationToken cancellationToken = default);
    Task<CategoryDto> GetByIdAsync(int id, string? userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<CategoryDto> CreateAsync(CreateCategoryDto dto, string userId, CancellationToken cancellationToken = default);
    Task<CategoryDto> UpdateAsync(int id, UpdateCategoryDto dto, string userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, string userId, bool isAdmin, CancellationToken cancellationToken = default);
}
