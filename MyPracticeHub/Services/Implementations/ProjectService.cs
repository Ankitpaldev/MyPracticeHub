using MyPracticeHub.Helpers;
using MyPracticeHub.Mapping;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Projects;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Models.Enums;
using MyPracticeHub.Repositories.Interfaces;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Services.Implementations;

public sealed class ProjectService : IProjectService
{
    private readonly IProjectRepository _projectRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IActivityRepository _activityRepository;

    public ProjectService(
        IProjectRepository projectRepository,
        ICategoryRepository categoryRepository,
        IActivityRepository activityRepository)
    {
        _projectRepository = projectRepository;
        _categoryRepository = categoryRepository;
        _activityRepository = activityRepository;
    }

    public async Task<PagedResult<ProjectListItemDto>> GetPagedAsync(
        string userId,
        bool isAdmin,
        ProjectFilterQueryDto filter,
        CancellationToken cancellationToken = default)
    {
        var pagedEntities = await _projectRepository.GetPagedAsync(userId, isAdmin, filter, cancellationToken);

        return new PagedResult<ProjectListItemDto>
        {
            Items = pagedEntities.Items.Select(p => p.ToListItemDto()).ToList(),
            PageNumber = pagedEntities.PageNumber,
            PageSize = pagedEntities.PageSize,
            TotalCount = pagedEntities.TotalCount
        };
    }

    public async Task<ProjectDetailDto> GetByIdAsync(
        int id,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var project = await GetAuthorizedProjectAsync(id, userId, isAdmin, cancellationToken);
        return project.ToDetailDto();
    }

    public async Task<ProjectDetailDto> CreateAsync(
        CreateProjectDto dto,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(dto.CategoryId, cancellationToken)
            ?? throw new NotFoundException($"Category with ID {dto.CategoryId} does not exist.");

        ValidateDateRange(dto.StartDate, dto.EndDate);

        var progress = NormalizeProgress(dto.Status, dto.ProgressPercentage);
        var now = DateTime.UtcNow;

        var project = new PracticeProject
        {
            Name = dto.Name.Trim(),
            Description = dto.Description.Trim(),
            CategoryId = category.Id,
            UserId = userId,
            DifficultyLevel = dto.DifficultyLevel,
            Status = dto.Status,
            ProgressPercentage = progress,
            StartDate = dto.StartDate ?? (dto.Status != ProjectStatus.NotStarted ? now.Date : null),
            EndDate = dto.EndDate ?? (dto.Status == ProjectStatus.Completed ? now.Date : null),
            LearningNotes = dto.LearningNotes?.Trim(),
            RepositoryUrl = dto.RepositoryUrl?.Trim(),
            DemoUrl = dto.DemoUrl?.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        foreach (var tech in dto.Technologies
            .Where(t => !string.IsNullOrWhiteSpace(t.Name))
            .DistinctBy(t => t.Name.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            project.Technologies.Add(new ProjectTechnology
            {
                Name = tech.Name.Trim(),
                Version = tech.Version?.Trim(),
                CategoryTag = tech.CategoryTag?.Trim(),
                CreatedAt = now
            });
        }

        await _projectRepository.AddAsync(project, cancellationToken);
        await _projectRepository.SaveChangesAsync(cancellationToken);

        await LogActivityAsync(
            project.Id,
            userId,
            ActivityType.ProjectCreated,
            $"Created '{project.Name}'",
            $"Added to {category.Name} ({project.DifficultyLevel})",
            cancellationToken);

        var created = await _projectRepository.GetDetailedByIdAsync(project.Id, cancellationToken);
        return created!.ToDetailDto();
    }

    public async Task<ProjectDetailDto> UpdateAsync(
        int id,
        UpdateProjectDto dto,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var project = await GetAuthorizedProjectAsync(id, userId, isAdmin, cancellationToken);
        var category = await _categoryRepository.GetByIdAsync(dto.CategoryId, cancellationToken)
            ?? throw new NotFoundException($"Category with ID {dto.CategoryId} does not exist.");

        var effectiveStartDate = dto.StartDate ?? project.StartDate;
        ValidateDateRange(effectiveStartDate, dto.EndDate);

        var previousStatus = project.Status;
        var now = DateTime.UtcNow;

        project.Name = dto.Name.Trim();
        project.Description = dto.Description.Trim();
        project.CategoryId = category.Id;
        project.DifficultyLevel = dto.DifficultyLevel;
        project.Status = dto.Status;
        project.ProgressPercentage = NormalizeProgress(dto.Status, dto.ProgressPercentage);
        project.StartDate = dto.StartDate ?? project.StartDate;
        project.EndDate = dto.Status == ProjectStatus.Completed
            ? dto.EndDate ?? project.EndDate ?? now.Date
            : dto.EndDate;
        project.LearningNotes = dto.LearningNotes?.Trim();
        project.RepositoryUrl = dto.RepositoryUrl?.Trim();
        project.DemoUrl = dto.DemoUrl?.Trim();
        project.UpdatedAt = now;

        if (dto.Technologies is not null)
        {
            SyncTechnologies(project, dto.Technologies, now);
        }

        _projectRepository.Update(project);
        await _projectRepository.SaveChangesAsync(cancellationToken);

        var activityType = previousStatus != project.Status
            ? ActivityType.StatusChanged
            : ActivityType.ProjectUpdated;
        var activityTitle = previousStatus != project.Status
            ? $"Marked '{project.Name}' as {project.Status}"
            : $"Updated '{project.Name}'";

        await LogActivityAsync(project.Id, userId, activityType, activityTitle, $"Progress: {project.ProgressPercentage}%", cancellationToken);

        var updated = await _projectRepository.GetDetailedByIdAsync(project.Id, cancellationToken);
        return updated!.ToDetailDto();
    }

    public async Task<ProjectDetailDto> UpdateStatusAsync(
        int id,
        UpdateProjectStatusDto dto,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var project = await GetAuthorizedProjectAsync(id, userId, isAdmin, cancellationToken);
        var now = DateTime.UtcNow;

        project.Status = dto.Status;
        var requestedProgress = dto.ProgressPercentage
            ?? (dto.Status == ProjectStatus.NotStarted ? 0 : project.ProgressPercentage);
        project.ProgressPercentage = NormalizeProgress(dto.Status, requestedProgress);
        if (dto.Status == ProjectStatus.InProgress && !project.StartDate.HasValue)
        {
            project.StartDate = now.Date;
        }
        if (dto.Status == ProjectStatus.Completed && !project.EndDate.HasValue)
        {
            project.EndDate = now.Date;
        }
        project.UpdatedAt = now;

        _projectRepository.Update(project);
        await _projectRepository.SaveChangesAsync(cancellationToken);

        await LogActivityAsync(
            project.Id,
            userId,
            ActivityType.StatusChanged,
            $"Status changed to {project.Status} for '{project.Name}'",
            $"Progress: {project.ProgressPercentage}%",
            cancellationToken);

        return project.ToDetailDto();
    }

    public async Task DeleteAsync(
        int id,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var project = await GetAuthorizedProjectAsync(id, userId, isAdmin, cancellationToken);
        var projectName = project.Name;

        _projectRepository.Remove(project);
        await _projectRepository.SaveChangesAsync(cancellationToken);

        await LogActivityAsync(
            null,
            userId,
            ActivityType.ProjectDeleted,
            $"Deleted project '{projectName}'",
            null,
            cancellationToken);
    }

    public async Task<ProjectTechnologyDto> AddTechnologyAsync(
        int projectId,
        AddTechnologyDto dto,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var project = await GetAuthorizedProjectAsync(projectId, userId, isAdmin, cancellationToken);
        var techName = dto.Name.Trim();

        if (project.Technologies.Any(t => t.Name.Equals(techName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ConflictException($"Technology '{techName}' is already attached to this project.");
        }

        var technology = new ProjectTechnology
        {
            PracticeProjectId = project.Id,
            Name = techName,
            Version = dto.Version?.Trim(),
            CategoryTag = dto.CategoryTag?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        project.Technologies.Add(technology);
        project.UpdatedAt = DateTime.UtcNow;
        await _projectRepository.SaveChangesAsync(cancellationToken);

        await LogActivityAsync(
            project.Id,
            userId,
            ActivityType.TechnologyAdded,
            $"Added {technology.Name} to '{project.Name}'",
            technology.CategoryTag,
            cancellationToken);

        return technology.ToDto();
    }

    public async Task RemoveTechnologyAsync(
        int projectId,
        int technologyId,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var project = await GetAuthorizedProjectAsync(projectId, userId, isAdmin, cancellationToken);
        var technology = await _projectRepository.GetTechnologyByIdAsync(projectId, technologyId, cancellationToken)
            ?? throw new NotFoundException($"Technology with ID {technologyId} was not found on project {projectId}.");

        project.Technologies.Remove(technology);
        project.UpdatedAt = DateTime.UtcNow;
        await _projectRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task<ProjectNoteDto> AddNoteAsync(
        int projectId,
        CreateProjectNoteDto dto,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var project = await GetAuthorizedProjectAsync(projectId, userId, isAdmin, cancellationToken);
        var now = DateTime.UtcNow;

        var note = new ProjectNote
        {
            PracticeProjectId = project.Id,
            Title = dto.Title.Trim(),
            Content = dto.Content.Trim(),
            NoteType = dto.NoteType,
            CreatedAt = now,
            UpdatedAt = now
        };

        project.Notes.Add(note);
        project.UpdatedAt = now;
        await _projectRepository.SaveChangesAsync(cancellationToken);

        await LogActivityAsync(
            project.Id,
            userId,
            ActivityType.NoteAdded,
            $"Added note '{note.Title}' on '{project.Name}'",
            note.NoteType.ToString(),
            cancellationToken);

        return note.ToDto();
    }

    public async Task RemoveNoteAsync(
        int projectId,
        int noteId,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var project = await GetAuthorizedProjectAsync(projectId, userId, isAdmin, cancellationToken);
        var note = await _projectRepository.GetNoteByIdAsync(projectId, noteId, cancellationToken)
            ?? throw new NotFoundException($"Note with ID {noteId} was not found on project {projectId}.");

        project.Notes.Remove(note);
        project.UpdatedAt = DateTime.UtcNow;
        await _projectRepository.SaveChangesAsync(cancellationToken);
    }

    private async Task<PracticeProject> GetAuthorizedProjectAsync(
        int id,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var project = await _projectRepository.GetDetailedByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Practice project with ID {id} was not found.");

        if (!isAdmin && project.UserId != userId)
        {
            throw new ForbiddenException("You do not have permission to access or modify this project.");
        }

        return project;
    }

    private static void ValidateDateRange(DateTime? startDate, DateTime? endDate)
    {
        if (startDate.HasValue && endDate.HasValue && endDate.Value.Date < startDate.Value.Date)
        {
            throw new BadRequestException("Completion date cannot be earlier than start date.");
        }
    }

    private static int NormalizeProgress(ProjectStatus status, int requestedProgress) =>
        status switch
        {
            ProjectStatus.Completed => 100,
            ProjectStatus.NotStarted => Math.Clamp(requestedProgress, 0, 25),
            _ => Math.Clamp(requestedProgress == 0 ? 25 : requestedProgress, 0, 99)
        };

    private static void SyncTechnologies(PracticeProject project, List<AddTechnologyDto> incoming, DateTime now)
    {
        var desired = incoming
            .Where(t => !string.IsNullOrWhiteSpace(t.Name))
            .DistinctBy(t => t.Name.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToList();

        var desiredNames = desired.Select(d => d.Name.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var toRemove = project.Technologies.Where(t => !desiredNames.Contains(t.Name)).ToList();
        foreach (var item in toRemove)
        {
            project.Technologies.Remove(item);
        }

        var existingNames = project.Technologies.Select(t => t.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var tech in desired)
        {
            var name = tech.Name.Trim();
            if (!existingNames.Contains(name))
            {
                project.Technologies.Add(new ProjectTechnology
                {
                    PracticeProjectId = project.Id,
                    Name = name,
                    Version = tech.Version?.Trim(),
                    CategoryTag = tech.CategoryTag?.Trim(),
                    CreatedAt = now
                });
            }
        }
    }

    private async Task LogActivityAsync(
        int? projectId,
        string userId,
        ActivityType actionType,
        string title,
        string? description,
        CancellationToken cancellationToken)
    {
        await _activityRepository.AddAsync(new ProjectActivity
        {
            PracticeProjectId = projectId,
            UserId = userId,
            ActionType = actionType,
            Title = title,
            Description = description,
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        await _activityRepository.SaveChangesAsync(cancellationToken);
    }
}
