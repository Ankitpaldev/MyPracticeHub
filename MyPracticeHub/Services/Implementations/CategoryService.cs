using MyPracticeHub.Helpers;
using MyPracticeHub.Mapping;
using MyPracticeHub.Models.DTOs.Categories;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Models.Enums;
using MyPracticeHub.Repositories.Interfaces;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Services.Implementations;

public sealed class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly IActivityRepository _activityRepository;

    public CategoryService(
        ICategoryRepository categoryRepository,
        IActivityRepository activityRepository)
    {
        _categoryRepository = categoryRepository;
        _activityRepository = activityRepository;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(
        string? userId,
        bool isAdmin,
        string? search = null,
        bool? isPredefined = null,
        CancellationToken cancellationToken = default)
    {
        var categories = await _categoryRepository.GetAllWithProjectsAsync(search, isPredefined, cancellationToken);
        var scopeUserId = isAdmin ? null : userId;
        return categories.Select(c => c.ToDto(scopeUserId)).ToList();
    }

    public async Task<CategoryDto> GetByIdAsync(
        int id,
        string? userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdWithProjectsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Category with ID {id} was not found.");

        return category.ToDto(isAdmin ? null : userId);
    }

    public async Task<CategoryDto> CreateAsync(
        CreateCategoryDto dto,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var trimmedName = dto.Name.Trim();
        var slug = SlugHelper.GenerateSlug(trimmedName);

        if (await _categoryRepository.ExistsByNameOrSlugAsync(trimmedName, slug, null, cancellationToken))
        {
            throw new ConflictException($"Category '{trimmedName}' already exists.");
        }

        var maxOrder = await _categoryRepository.GetMaxDisplayOrderAsync(cancellationToken);

        var category = new ProjectCategory
        {
            Name = trimmedName,
            Slug = slug,
            Description = dto.Description?.Trim(),
            IconClass = string.IsNullOrWhiteSpace(dto.IconClass) ? "bi-code-square" : dto.IconClass.Trim(),
            ColorHex = string.IsNullOrWhiteSpace(dto.ColorHex) ? "#0ea5e9" : dto.ColorHex.Trim(),
            IsPredefined = false,
            DisplayOrder = maxOrder + 1,
            CreatedByUserId = userId,
            CreatedAt = DateTime.UtcNow
        };

        await _categoryRepository.AddAsync(category, cancellationToken);
        await _categoryRepository.SaveChangesAsync(cancellationToken);

        await _activityRepository.AddAsync(new ProjectActivity
        {
            UserId = userId,
            ActionType = ActivityType.CategoryCreated,
            Title = $"Created category '{category.Name}'",
            Description = category.Description,
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);
        await _activityRepository.SaveChangesAsync(cancellationToken);

        return category.ToDto(userId);
    }

    public async Task<CategoryDto> UpdateAsync(
        int id,
        UpdateCategoryDto dto,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdWithProjectsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Category with ID {id} was not found.");

        if (category.IsPredefined && !isAdmin)
        {
            throw new ForbiddenException("Only administrators can modify predefined categories.");
        }

        if (!category.IsPredefined && category.CreatedByUserId != userId && !isAdmin)
        {
            throw new ForbiddenException("You do not have permission to update this category.");
        }

        var trimmedName = dto.Name.Trim();
        var slug = SlugHelper.GenerateSlug(trimmedName);

        if (await _categoryRepository.ExistsByNameOrSlugAsync(trimmedName, slug, id, cancellationToken))
        {
            throw new ConflictException($"Another category named '{trimmedName}' already exists.");
        }

        category.Name = trimmedName;
        category.Slug = slug;
        category.Description = dto.Description?.Trim();
        category.IconClass = string.IsNullOrWhiteSpace(dto.IconClass) ? category.IconClass : dto.IconClass.Trim();
        category.ColorHex = string.IsNullOrWhiteSpace(dto.ColorHex) ? category.ColorHex : dto.ColorHex.Trim();

        _categoryRepository.Update(category);
        await _categoryRepository.SaveChangesAsync(cancellationToken);

        return category.ToDto(isAdmin ? null : userId);
    }

    public async Task DeleteAsync(
        int id,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdWithProjectsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Category with ID {id} was not found.");

        if (category.IsPredefined)
        {
            throw new ForbiddenException("Predefined practice categories cannot be deleted.");
        }

        if (category.CreatedByUserId != userId && !isAdmin)
        {
            throw new ForbiddenException("You do not have permission to delete this category.");
        }

        if (category.Projects.Any())
        {
            throw new ConflictException("Cannot delete a category that still contains practice projects.");
        }

        _categoryRepository.Remove(category);
        await _categoryRepository.SaveChangesAsync(cancellationToken);
    }
}
