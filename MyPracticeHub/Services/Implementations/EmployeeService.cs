using MyPracticeHub.Helpers;
using MyPracticeHub.Mapping;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Employees;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Repositories.Interfaces;
using MyPracticeHub.Services.Interfaces;

namespace MyPracticeHub.Services.Implementations;

public sealed class EmployeeService : IEmployeeService
{
    private readonly IEmployeeRepository _employeeRepository;

    public EmployeeService(IEmployeeRepository employeeRepository)
    {
        _employeeRepository = employeeRepository;
    }

    public async Task<PagedResult<EmployeeDto>> GetPagedAsync(
        EmployeeFilterQueryDto filter,
        CancellationToken cancellationToken = default)
    {
        var paged = await _employeeRepository.GetPagedAsync(filter, cancellationToken);
        return new PagedResult<EmployeeDto>
        {
            Items = paged.Items.Select(e => e.ToDto()).ToList(),
            PageNumber = paged.PageNumber,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };
    }

    public async Task<EmployeeDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var employee = await _employeeRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Employee with ID {id} was not found.");

        return employee.ToDto();
    }

    public Task<EmployeeSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default) =>
        _employeeRepository.GetSummaryAsync(cancellationToken);

    public async Task<EmployeeDto> CreateAsync(CreateEmployeeDto dto, CancellationToken cancellationToken = default)
    {
        var email = dto.Email.Trim();
        if (await _employeeRepository.ExistsByEmailAsync(email, null, cancellationToken))
        {
            throw new ConflictException($"An employee with email '{email}' already exists.");
        }

        var now = DateTime.UtcNow;
        var employee = new Employee
        {
            FullName = dto.FullName.Trim(),
            Email = email,
            PhoneNumber = dto.PhoneNumber.Trim(),
            Department = dto.Department.Trim(),
            Designation = dto.Designation.Trim(),
            Salary = dto.Salary,
            JoiningDate = dto.JoiningDate.Date,
            Status = dto.Status,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _employeeRepository.AddAsync(employee, cancellationToken);
        await _employeeRepository.SaveChangesAsync(cancellationToken);

        return employee.ToDto();
    }

    public async Task<EmployeeDto> UpdateAsync(int id, UpdateEmployeeDto dto, CancellationToken cancellationToken = default)
    {
        var employee = await _employeeRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Employee with ID {id} was not found.");

        var email = dto.Email.Trim();
        if (await _employeeRepository.ExistsByEmailAsync(email, id, cancellationToken))
        {
            throw new ConflictException($"Another employee with email '{email}' already exists.");
        }

        employee.FullName = dto.FullName.Trim();
        employee.Email = email;
        employee.PhoneNumber = dto.PhoneNumber.Trim();
        employee.Department = dto.Department.Trim();
        employee.Designation = dto.Designation.Trim();
        employee.Salary = dto.Salary;
        employee.JoiningDate = dto.JoiningDate.Date;
        employee.Status = dto.Status;
        employee.UpdatedAt = DateTime.UtcNow;

        _employeeRepository.Update(employee);
        await _employeeRepository.SaveChangesAsync(cancellationToken);

        return employee.ToDto();
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var employee = await _employeeRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Employee with ID {id} was not found.");

        _employeeRepository.Remove(employee);
        await _employeeRepository.SaveChangesAsync(cancellationToken);
    }
}
