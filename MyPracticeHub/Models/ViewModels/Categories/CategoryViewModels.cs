using MyPracticeHub.Models.DTOs.Categories;
using System.ComponentModel.DataAnnotations;

namespace MyPracticeHub.Models.ViewModels.Categories;

public sealed class CategoryIndexViewModel
{
    public IReadOnlyList<CategoryDto> PredefinedCategories { get; set; } = Array.Empty<CategoryDto>();
    public IReadOnlyList<CategoryDto> CustomCategories { get; set; } = Array.Empty<CategoryDto>();
    public CreateCategoryViewModel NewCategory { get; set; } = new();
}

public sealed class CreateCategoryViewModel
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Display(Name = "Bootstrap Icon")]
    [StringLength(60)]
    public string IconClass { get; set; } = "bi-code-slash";

    [Display(Name = "Badge Color")]
    [StringLength(20)]
    public string ColorHex { get; set; } = "#0ea5e9";
}
