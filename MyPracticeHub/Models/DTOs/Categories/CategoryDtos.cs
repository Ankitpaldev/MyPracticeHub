namespace MyPracticeHub.Models.DTOs.Categories;

public sealed class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string IconClass { get; set; } = "bi-folder2-open";
    public string ColorHex { get; set; } = "#4f46e5";
    public bool IsPredefined { get; set; }
    public int DisplayOrder { get; set; }
    public int ProjectCount { get; set; }
    public int CompletedProjectCount { get; set; }
    public string? CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class CreateCategoryDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string IconClass { get; set; } = "bi-code-square";
    public string ColorHex { get; set; } = "#0ea5e9";
}

public sealed class UpdateCategoryDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string IconClass { get; set; } = "bi-code-square";
    public string ColorHex { get; set; } = "#0ea5e9";
}
