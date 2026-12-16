using MyPracticeHub.Models.DTOs.Employees;
using MyPracticeHub.Models.Entities;

namespace MyPracticeHub.Mapping;

public static class EmployeeMappings
{
    public static EmployeeDto ToDto(this Employee entity) =>
        new()
        {
            Id = entity.Id,
            FullName = entity.FullName,
            Email = entity.Email,
            PhoneNumber = entity.PhoneNumber,
            Department = entity.Department,
            Designation = entity.Designation,
            Salary = entity.Salary,
            JoiningDate = entity.JoiningDate,
            Status = entity.Status,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
}
