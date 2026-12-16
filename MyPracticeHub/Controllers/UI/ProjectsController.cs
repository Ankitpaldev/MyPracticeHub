using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MyPracticeHub.Extensions;
using MyPracticeHub.Mapping;
using MyPracticeHub.Models.DTOs.Projects;
using MyPracticeHub.Models.ViewModels.Projects;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Controllers.UI;

[Authorize]
public sealed class ProjectsController : Controller
{
    private readonly IProjectService _projectService;
    private readonly ICategoryService _categoryService;

    public ProjectsController(
        IProjectService projectService,
        ICategoryService categoryService)
    {
        _projectService = projectService;
        _categoryService = categoryService;
    }

    public async Task<IActionResult> Index([FromQuery] ProjectFilterQueryDto filter, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var isAdmin = User.IsAdmin();

        var projects = await _projectService.GetPagedAsync(userId, isAdmin, filter, cancellationToken);
        var categories = await GetCategorySelectListAsync(userId, isAdmin, filter.CategoryId, cancellationToken);

        var vm = new ProjectIndexViewModel
        {
            Projects = projects,
            Filter = filter,
            Categories = categories
        };

        return View(vm);
    }

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var project = await _projectService.GetByIdAsync(id, User.GetUserId(), User.IsAdmin(), cancellationToken);
        return View(new ProjectDetailsViewModel { Project = project });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? categoryId, CancellationToken cancellationToken)
    {
        var categories = await GetCategorySelectListAsync(User.GetUserId(), User.IsAdmin(), categoryId, cancellationToken);
        var vm = new ProjectFormViewModel
        {
            CategoryId = categoryId ?? 0,
            StartDate = DateTime.UtcNow.Date,
            Categories = categories
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProjectFormViewModel model, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var isAdmin = User.IsAdmin();

        if (!ModelState.IsValid)
        {
            model.Categories = await GetCategorySelectListAsync(userId, isAdmin, model.CategoryId, cancellationToken);
            return View(model);
        }

        var created = await _projectService.CreateAsync(model.ToCreateDto(), userId, cancellationToken);
        TempData["SuccessMessage"] = $"Practice project '{created.Name}' created successfully.";
        return RedirectToAction(nameof(Details), new { id = created.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var isAdmin = User.IsAdmin();
        var project = await _projectService.GetByIdAsync(id, userId, isAdmin, cancellationToken);

        var vm = project.ToFormViewModel();
        vm.Categories = await GetCategorySelectListAsync(userId, isAdmin, vm.CategoryId, cancellationToken);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProjectFormViewModel model, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var isAdmin = User.IsAdmin();

        if (!ModelState.IsValid)
        {
            model.Categories = await GetCategorySelectListAsync(userId, isAdmin, model.CategoryId, cancellationToken);
            return View(model);
        }

        var updated = await _projectService.UpdateAsync(id, model.ToUpdateDto(), userId, isAdmin, cancellationToken);
        TempData["SuccessMessage"] = $"Practice project '{updated.Name}' updated.";
        return RedirectToAction(nameof(Details), new { id = updated.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, UpdateProjectStatusDto dto, CancellationToken cancellationToken)
    {
        var updated = await _projectService.UpdateStatusAsync(id, dto, User.GetUserId(), User.IsAdmin(), cancellationToken);

        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
        {
            return Json(new { success = true, status = updated.Status.ToString(), progress = updated.ProgressPercentage });
        }

        TempData["SuccessMessage"] = $"Status updated to {updated.Status}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _projectService.DeleteAsync(id, User.GetUserId(), User.IsAdmin(), cancellationToken);
        TempData["SuccessMessage"] = "Practice project deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddNote(int id, [Bind(Prefix = "NewNote")] CreateProjectNoteViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Please provide a valid title and content for your learning note.";
            return RedirectToAction(nameof(Details), new { id });
        }

        await _projectService.AddNoteAsync(id, new CreateProjectNoteDto
        {
            Title = model.Title,
            Content = model.Content,
            NoteType = model.NoteType
        }, User.GetUserId(), User.IsAdmin(), cancellationToken);

        TempData["SuccessMessage"] = "Learning note added.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteNote(int id, int noteId, CancellationToken cancellationToken)
    {
        await _projectService.RemoveNoteAsync(id, noteId, User.GetUserId(), User.IsAdmin(), cancellationToken);
        TempData["SuccessMessage"] = "Learning note removed.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTechnology(int id, [Bind(Prefix = "NewTechnology")] AddTechnologyViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Please enter a valid technology name.";
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _projectService.AddTechnologyAsync(id, new AddTechnologyDto
            {
                Name = model.Name,
                Version = model.Version,
                CategoryTag = model.CategoryTag
            }, User.GetUserId(), User.IsAdmin(), cancellationToken);

            TempData["SuccessMessage"] = $"Technology '{model.Name}' added.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTechnology(int id, int techId, CancellationToken cancellationToken)
    {
        await _projectService.RemoveTechnologyAsync(id, techId, User.GetUserId(), User.IsAdmin(), cancellationToken);
        TempData["SuccessMessage"] = "Technology removed.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IEnumerable<SelectListItem>> GetCategorySelectListAsync(
        string userId,
        bool isAdmin,
        int? selectedId,
        CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetAllAsync(userId, isAdmin, cancellationToken: cancellationToken);
        return categories.Select(c => new SelectListItem
        {
            Value = c.Id.ToString(),
            Text = c.IsPredefined ? c.Name : $"{c.Name} (Custom)",
            Selected = selectedId.HasValue && c.Id == selectedId.Value
        }).ToList();
    }
}
