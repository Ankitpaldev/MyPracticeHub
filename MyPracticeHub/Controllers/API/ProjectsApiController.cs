using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Projects;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Controllers.API;

[Route("api/projects")]
public sealed class ProjectsApiController : BaseApiController
{
    private readonly IProjectService _projectService;

    public ProjectsApiController(IProjectService projectService)
    {
        _projectService = projectService;
    }

    /// <summary>
    /// Retrieves a paginated, filtered, and sorted list of practice projects.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ProjectListItemDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] ProjectFilterQueryDto filter, CancellationToken cancellationToken)
    {
        var result = await _projectService.GetPagedAsync(CurrentUserId, IsCurrentUserAdmin, filter, cancellationToken);
        return OkResponse(result, "Practice projects retrieved.");
    }

    /// <summary>
    /// Retrieves full details for a specific practice project including technologies and learning notes.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<ProjectDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var project = await _projectService.GetByIdAsync(id, CurrentUserId, IsCurrentUserAdmin, cancellationToken);
        return OkResponse(project, "Project details retrieved.");
    }

    /// <summary>
    /// Creates a new practice project.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ProjectDetailDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateProjectDto dto, CancellationToken cancellationToken)
    {
        var created = await _projectService.CreateAsync(dto, CurrentUserId, cancellationToken);
        return CreatedResponse(nameof(GetById), new { id = created.Id }, created, "Practice project created.");
    }

    /// <summary>
    /// Updates an existing practice project.
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<ProjectDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProjectDto dto, CancellationToken cancellationToken)
    {
        var updated = await _projectService.UpdateAsync(id, dto, CurrentUserId, IsCurrentUserAdmin, cancellationToken);
        return OkResponse(updated, "Practice project updated.");
    }

    /// <summary>
    /// Updates only the status and progress percentage of a practice project.
    /// </summary>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(ApiResponse<ProjectDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateProjectStatusDto dto, CancellationToken cancellationToken)
    {
        var updated = await _projectService.UpdateStatusAsync(id, dto, CurrentUserId, IsCurrentUserAdmin, cancellationToken);
        return OkResponse(updated, "Project status updated.");
    }

    /// <summary>
    /// Deletes a practice project.
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _projectService.DeleteAsync(id, CurrentUserId, IsCurrentUserAdmin, cancellationToken);
        return OkResponse(new { deletedId = id }, "Practice project deleted.");
    }

    /// <summary>
    /// Adds a technology tag to a practice project.
    /// </summary>
    [HttpPost("{id:int}/technologies")]
    [ProducesResponseType(typeof(ApiResponse<ProjectTechnologyDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> AddTechnology(int id, [FromBody] AddTechnologyDto dto, CancellationToken cancellationToken)
    {
        var tech = await _projectService.AddTechnologyAsync(id, dto, CurrentUserId, IsCurrentUserAdmin, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<ProjectTechnologyDto>.Ok(tech, "Technology added."));
    }

    /// <summary>
    /// Removes a technology tag from a practice project.
    /// </summary>
    [HttpDelete("{id:int}/technologies/{techId:int}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveTechnology(int id, int techId, CancellationToken cancellationToken)
    {
        await _projectService.RemoveTechnologyAsync(id, techId, CurrentUserId, IsCurrentUserAdmin, cancellationToken);
        return OkResponse(new { deletedTechnologyId = techId }, "Technology removed.");
    }

    /// <summary>
    /// Adds a timestamped learning note to a practice project.
    /// </summary>
    [HttpPost("{id:int}/notes")]
    [ProducesResponseType(typeof(ApiResponse<ProjectNoteDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> AddNote(int id, [FromBody] CreateProjectNoteDto dto, CancellationToken cancellationToken)
    {
        var note = await _projectService.AddNoteAsync(id, dto, CurrentUserId, IsCurrentUserAdmin, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<ProjectNoteDto>.Ok(note, "Learning note added."));
    }

    /// <summary>
    /// Deletes a learning note from a practice project.
    /// </summary>
    [HttpDelete("{id:int}/notes/{noteId:int}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveNote(int id, int noteId, CancellationToken cancellationToken)
    {
        await _projectService.RemoveNoteAsync(id, noteId, CurrentUserId, IsCurrentUserAdmin, cancellationToken);
        return OkResponse(new { deletedNoteId = noteId }, "Learning note removed.");
    }
}
