using Microsoft.EntityFrameworkCore;
using MyPracticeHub.Data;
using MyPracticeHub.Helpers;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Employees;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Models.Enums;
using MyPracticeHub.Repositories.Interfaces;

namespace MyPracticeHub.Repositories.Implementations;

public sealed class EmployeeRepository : Repository<Employee>, IEmployeeRepository
{
    public EmployeeRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<PagedResult<Employee>> GetPagedAsync(
        EmployeeFilterQueryDto filter,
        CancellationToken cancellationToken = default)
    {
        var query = Context.Employees.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(e =>
                e.FullName.Contains(term) ||
                e.Email.Contains(term) ||
                e.Designation.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(filter.Department))
        {
            var dept = filter.Department.Trim();
            query = query.Where(e => e.Department == dept);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(e => e.Status == filter.Status.Value);
        }

        query = ApplySorting(query, filter.SortBy, filter.SortDirection);

        var pageNumber = Math.Max(1, filter.PageNumber);
        var pageSize = Math.Clamp(filter.PageSize, 1, AppConstants.Pagination.MaxPageSize);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Employee>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<bool> ExistsByEmailAsync(string email, int? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var query = Context.Employees.AsNoTracking();
        if (excludeId.HasValue)
        {
            query = query.Where(e => e.Id != excludeId.Value);
        }

        return await query.AnyAsync(e => e.Email.ToLower() == normalized, cancellationToken);
    }

    public async Task<EmployeeSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var employees = await Context.Employees
            .AsNoTracking()
            .Select(e => new { e.Status, e.Department })
            .ToListAsync(cancellationToken);

        return new EmployeeSummaryDto
        {
            TotalCount = employees.Count,
            ActiveCount = employees.Count(e => e.Status == EmployeeStatus.Active),
            OnLeaveCount = employees.Count(e => e.Status == EmployeeStatus.OnLeave),
            InactiveCount = employees.Count(e => e.Status == EmployeeStatus.Inactive),
            Departments = employees
                .Select(e => e.Department)
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(d => d)
                .ToList()
        };
    }

    private static IQueryable<Employee> ApplySorting(IQueryable<Employee> query, string sortBy, string sortDirection)
    {
        var isAsc = string.Equals(sortDirection, "asc", StringComparison.OrdinalIgnoreCase);

        return sortBy.ToLowerInvariant() switch
        {
            "fullname" => isAsc ? query.OrderBy(e => e.FullName) : query.OrderByDescending(e => e.FullName),
            "email" => isAsc ? query.OrderBy(e => e.Email) : query.OrderByDescending(e => e.Email),
            "department" => isAsc ? query.OrderBy(e => e.Department) : query.OrderByDescending(e => e.Department),
            "designation" => isAsc ? query.OrderBy(e => e.Designation) : query.OrderByDescending(e => e.Designation),
            "salary" => isAsc ? query.OrderBy(e => e.Salary) : query.OrderByDescending(e => e.Salary),
            "joiningdate" => isAsc ? query.OrderBy(e => e.JoiningDate) : query.OrderByDescending(e => e.JoiningDate),
            "status" => isAsc ? query.OrderBy(e => e.Status) : query.OrderByDescending(e => e.Status),
            _ => isAsc ? query.OrderBy(e => e.Id) : query.OrderByDescending(e => e.Id)
        };
    }
}
