using Microsoft.AspNetCore.Mvc.Rendering;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Projects;
using MyPracticeHub.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace MyPracticeHub.Models.ViewModels.Projects;

public sealed class ProjectIndexViewModel
{
    public PagedResult<ProjectListItemDto> Projects { get; set; } = new();
    public ProjectFilterQueryDto Filter { get; set; } = new();
    public IEnumerable<SelectListItem> Categories { get; set; } = Enumerable.Empty<SelectListItem>();
}

public sealed class ProjectFormViewModel : IValidatableObject
{
    public int? Id { get; set; }

    [Required]
    [StringLength(150, MinimumLength = 3)]
    [Display(Name = "Project Name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(2000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Required]
    [Display(Name = "Difficulty Level")]
    public DifficultyLevel DifficultyLevel { get; set; } = DifficultyLevel.Intermediate;

    [Required]
    public ProjectStatus Status { get; set; } = ProjectStatus.NotStarted;

    [Range(0, 100)]
    [Display(Name = "Progress (%)")]
    public int ProgressPercentage { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Start Date")]
    public DateTime? StartDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Completion / Target Date")]
    public DateTime? EndDate { get; set; }

    [StringLength(4000)]
    [Display(Name = "Learning Notes")]
    public string? LearningNotes { get; set; }

    [Url]
    [StringLength(300)]
    [Display(Name = "GitHub / Repository URL")]
    public string? RepositoryUrl { get; set; }

    [Url]
    [StringLength(300)]
    [Display(Name = "Live Demo URL")]
    public string? DemoUrl { get; set; }

    [Display(Name = "Technologies Used (comma-separated, e.g. ASP.NET Core, EF Core, SQL Server)")]
    public string? TechnologiesInput { get; set; }

    public IEnumerable<SelectListItem> Categories { get; set; } = Enumerable.Empty<SelectListItem>();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartDate.HasValue && EndDate.HasValue && EndDate.Value.Date < StartDate.Value.Date)
        {
            yield return new ValidationResult(
                "Completion / Target Date cannot be earlier than Start Date.",
                new[] { nameof(EndDate) });
        }
    }
}

public sealed class ProjectDetailsViewModel
{
    public ProjectDetailDto Project { get; set; } = null!;
    public CreateProjectNoteViewModel NewNote { get; set; } = new();
    public AddTechnologyViewModel NewTechnology { get; set; } = new();
}

public sealed class CreateProjectNoteViewModel
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(4000, MinimumLength = 3)]
    public string Content { get; set; } = string.Empty;

    [Display(Name = "Note Type")]
    public NoteType NoteType { get; set; } = NoteType.General;
}

public sealed class AddTechnologyViewModel
{
    [Required]
    [StringLength(80)]
    [Display(Name = "Technology Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(40)]
    public string? Version { get; set; }

    [StringLength(50)]
    [Display(Name = "Layer / Tag")]
    public string? CategoryTag { get; set; }
}
