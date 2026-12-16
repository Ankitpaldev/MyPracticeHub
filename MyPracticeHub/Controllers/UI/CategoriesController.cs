using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Extensions;
using MyPracticeHub.Helpers;
using MyPracticeHub.Models.DTOs.Categories;
using MyPracticeHub.Models.ViewModels.Categories;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Controllers.UI;

[Authorize]
public sealed class CategoriesController : Controller
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    public async Task<IActionResult> Index(string? search, CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetAllAsync(
            User.GetUserId(),
            User.IsAdmin(),
            search: search,
            cancellationToken: cancellationToken);

        var vm = new CategoryIndexViewModel
        {
            PredefinedCategories = categories.Where(c => c.IsPredefined).ToList(),
            CustomCategories = categories.Where(c => !c.IsPredefined).ToList()
        };

        ViewBag.Search = search;
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Prefix = "NewCategory")] CreateCategoryViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Please enter a valid category name (minimum 2 characters).";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var created = await _categoryService.CreateAsync(new CreateCategoryDto
            {
                Name = model.Name,
                Description = model.Description,
                IconClass = model.IconClass,
                ColorHex = model.ColorHex
            }, User.GetUserId(), cancellationToken);

            TempData["SuccessMessage"] = $"Custom category '{created.Name}' added.";
        }
        catch (AppException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        try
        {
            await _categoryService.DeleteAsync(id, User.GetUserId(), User.IsAdmin(), cancellationToken);
            TempData["SuccessMessage"] = "Custom category deleted.";
        }
        catch (AppException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }
}
