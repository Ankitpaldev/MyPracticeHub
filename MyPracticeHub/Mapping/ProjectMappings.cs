using MyPracticeHub.Models.DTOs.Projects;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Models.ViewModels.Projects;

namespace MyPracticeHub.Mapping;

/// <summary>
/// Explicit, allocation-lean manual mapping extensions between PracticeProject entities, DTOs, and ViewModels.
/// </summary>
public static class ProjectMappings
{
    public static ProjectListItemDto ToListItemDto(this PracticeProject entity) =>
        new()
        {
            Id = entity.Id,
            Name = entity.Name,
            Description = entity.Description,
            CategoryId = entity.CategoryId,
            CategoryName = entity.Category?.Name ?? string.Empty,
            CategoryColor = entity.Category?.ColorHex ?? "#4f46e5",
            CategoryIcon = entity.Category?.IconClass ?? "bi-folder2-open",
            DifficultyLevel = entity.DifficultyLevel,
            Status = entity.Status,
            ProgressPercentage = entity.ProgressPercentage,
            StartDate = entity.StartDate,
            EndDate = entity.EndDate,
            Technologies = entity.Technologies.Select(t => t.Name).OrderBy(n => n).ToList(),
            NotesCount = entity.Notes.Count,
            UserId = entity.UserId,
            OwnerName = entity.User?.FullName ?? string.Empty,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };

    public static ProjectDetailDto ToDetailDto(this PracticeProject entity) =>
        new()
        {
            Id = entity.Id,
            Name = entity.Name,
            Description = entity.Description,
            CategoryId = entity.CategoryId,
            CategoryName = entity.Category?.Name ?? string.Empty,
            CategoryColor = entity.Category?.ColorHex ?? "#4f46e5",
            CategoryIcon = entity.Category?.IconClass ?? "bi-folder2-open",
            DifficultyLevel = entity.DifficultyLevel,
            Status = entity.Status,
            ProgressPercentage = entity.ProgressPercentage,
            StartDate = entity.StartDate,
            EndDate = entity.EndDate,
            LearningNotes = entity.LearningNotes,
            RepositoryUrl = entity.RepositoryUrl,
            DemoUrl = entity.DemoUrl,
            UserId = entity.UserId,
            OwnerName = entity.User?.FullName ?? string.Empty,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt,
            Technologies = entity.Technologies
                .OrderBy(t => t.Name)
                .Select(t => t.ToDto())
                .ToList(),
            Notes = entity.Notes
                .OrderByDescending(n => n.CreatedAt)
                .Select(n => n.ToDto())
                .ToList()
        };

    public static ProjectTechnologyDto ToDto(this ProjectTechnology entity) =>
        new()
        {
            Id = entity.Id,
            Name = entity.Name,
            Version = entity.Version,
            CategoryTag = entity.CategoryTag
        };

    public static ProjectNoteDto ToDto(this ProjectNote entity) =>
        new()
        {
            Id = entity.Id,
            PracticeProjectId = entity.PracticeProjectId,
            Title = entity.Title,
            Content = entity.Content,
            NoteType = entity.NoteType,
            CreatedAt = entity.CreatedAt
        };

    public static ProjectFormViewModel ToFormViewModel(this ProjectDetailDto dto) =>
        new()
        {
            Id = dto.Id,
            Name = dto.Name,
            Description = dto.Description,
            CategoryId = dto.CategoryId,
            DifficultyLevel = dto.DifficultyLevel,
            Status = dto.Status,
            ProgressPercentage = dto.ProgressPercentage,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            LearningNotes = dto.LearningNotes,
            RepositoryUrl = dto.RepositoryUrl,
            DemoUrl = dto.DemoUrl,
            TechnologiesInput = string.Join(", ", dto.Technologies.Select(t => t.Name))
        };

    public static CreateProjectDto ToCreateDto(this ProjectFormViewModel vm) =>
        new()
        {
            Name = vm.Name.Trim(),
            Description = vm.Description.Trim(),
            CategoryId = vm.CategoryId,
            DifficultyLevel = vm.DifficultyLevel,
            Status = vm.Status,
            ProgressPercentage = vm.ProgressPercentage,
            StartDate = vm.StartDate,
            EndDate = vm.EndDate,
            LearningNotes = vm.LearningNotes?.Trim(),
            RepositoryUrl = vm.RepositoryUrl?.Trim(),
            DemoUrl = vm.DemoUrl?.Trim(),
            Technologies = ParseTechnologiesInput(vm.TechnologiesInput)
        };

    public static UpdateProjectDto ToUpdateDto(this ProjectFormViewModel vm) =>
        new()
        {
            Name = vm.Name.Trim(),
            Description = vm.Description.Trim(),
            CategoryId = vm.CategoryId,
            DifficultyLevel = vm.DifficultyLevel,
            Status = vm.Status,
            ProgressPercentage = vm.ProgressPercentage,
            StartDate = vm.StartDate,
            EndDate = vm.EndDate,
            LearningNotes = vm.LearningNotes?.Trim(),
            RepositoryUrl = vm.RepositoryUrl?.Trim(),
            DemoUrl = vm.DemoUrl?.Trim(),
            Technologies = ParseTechnologiesInput(vm.TechnologiesInput)
        };

    private static List<AddTechnologyDto> ParseTechnologiesInput(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return new List<AddTechnologyDto>();

        return input
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(name => new AddTechnologyDto { Name = name })
            .ToList();
    }
}
