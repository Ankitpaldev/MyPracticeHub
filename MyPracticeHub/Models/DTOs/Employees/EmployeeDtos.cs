using MyPracticeHub.Helpers;
using MyPracticeHub.Models.Enums;

namespace MyPracticeHub.Models.DTOs.Employees;

public sealed class EmployeeFilterQueryDto
{
    public string? Search { get; set; }
    public string? Department { get; set; }
    public EmployeeStatus? Status { get; set; }
    public string SortBy { get; set; } = "Id";
    public string SortDirection { get; set; } = "desc";
    public int PageNumber { get; set; } = AppConstants.Pagination.DefaultPageNumber;
    public int PageSize { get; set; } = AppConstants.Pagination.DefaultPageSize;
}

public sealed class EmployeeDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public decimal Salary { get; set; }
    public DateTime JoiningDate { get; set; }
    public EmployeeStatus Status { get; set; }
    public string StatusLabel => Status switch
    {
        EmployeeStatus.Active => "Active",
        EmployeeStatus.OnLeave => "On Leave",
        _ => "Inactive"
    };
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class CreateEmployeeDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public decimal Salary { get; set; }
    public DateTime JoiningDate { get; set; } = DateTime.UtcNow.Date;
    public EmployeeStatus Status { get; set; } = EmployeeStatus.Active;
}

public sealed class UpdateEmployeeDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public decimal Salary { get; set; }
    public DateTime JoiningDate { get; set; }
    public EmployeeStatus Status { get; set; } = EmployeeStatus.Active;
}

public sealed class EmployeeSummaryDto
{
    public int TotalCount { get; set; }
    public int ActiveCount { get; set; }
    public int OnLeaveCount { get; set; }
    public int InactiveCount { get; set; }
    public IReadOnlyList<string> Departments { get; set; } = Array.Empty<string>();
}
