using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MyPracticeHub.Data;
using MyPracticeHub.Helpers;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Models.Enums;
using MyPracticeHub.Models.ViewModels.Admin;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Services.Implementations;

public sealed class AdminService : IAdminService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ICategoryService _categoryService;

    public AdminService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        ICategoryService categoryService)
    {
        _context = context;
        _userManager = userManager;
        _categoryService = categoryService;
    }

    public async Task<AdminDashboardViewModel> GetAdminDashboardAsync(CancellationToken cancellationToken = default)
    {
        var users = await _context.Users
            .AsNoTracking()
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.Email,
                u.JobTitle,
                u.IsActive,
                u.CreatedAt,
                ProjectCount = u.Projects.Count
            })
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync(cancellationToken);

        // Fetch all user-role assignments in one query to avoid N+1 Identity lookups.
        var userRolesLookup = await (
            from ur in _context.UserRoles.AsNoTracking()
            join r in _context.Roles.AsNoTracking() on ur.RoleId equals r.Id
            select new { ur.UserId, RoleName = r.Name ?? string.Empty })
            .ToListAsync(cancellationToken);

        var rolesByUser = userRolesLookup
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(x => x.RoleName).ToList());

        var userRows = users.Select(user => new AdminUserRowViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            JobTitle = user.JobTitle,
            IsActive = user.IsActive,
            ProjectCount = user.ProjectCount,
            Roles = rolesByUser.TryGetValue(user.Id, out var roles) ? roles : Array.Empty<string>(),
            CreatedAt = user.CreatedAt
        }).ToList();

        var totalProjects = await _context.PracticeProjects.CountAsync(cancellationToken);
        var completedProjects = await _context.PracticeProjects.CountAsync(p => p.Status == ProjectStatus.Completed, cancellationToken);
        var categories = await _categoryService.GetAllAsync(null, true, cancellationToken: cancellationToken);

        return new AdminDashboardViewModel
        {
            TotalUsers = users.Count,
            TotalProjects = totalProjects,
            TotalCategories = categories.Count,
            CompletedProjects = completedProjects,
            Users = userRows,
            Categories = categories
        };
    }

    public async Task ToggleUserActiveAsync(string targetUserId, string currentAdminId, CancellationToken cancellationToken = default)
    {
        if (targetUserId == currentAdminId)
        {
            throw new BadRequestException("You cannot deactivate your own administrator account.");
        }

        var user = await _userManager.FindByIdAsync(targetUserId)
            ?? throw new NotFoundException("User not found.");

        user.IsActive = !user.IsActive;
        await _userManager.UpdateAsync(user);
    }

    public async Task ToggleAdminRoleAsync(string targetUserId, string currentAdminId, CancellationToken cancellationToken = default)
    {
        if (targetUserId == currentAdminId)
        {
            throw new BadRequestException("You cannot remove your own Admin role.");
        }

        var user = await _userManager.FindByIdAsync(targetUserId)
            ?? throw new NotFoundException("User not found.");

        if (await _userManager.IsInRoleAsync(user, AppConstants.Roles.Admin))
        {
            await _userManager.RemoveFromRoleAsync(user, AppConstants.Roles.Admin);
            if (!await _userManager.IsInRoleAsync(user, AppConstants.Roles.User))
            {
                await _userManager.AddToRoleAsync(user, AppConstants.Roles.User);
            }
        }
        else
        {
            await _userManager.AddToRoleAsync(user, AppConstants.Roles.Admin);
        }
    }
}
