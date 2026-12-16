using MyPracticeHub.Helpers;
using MyPracticeHub.Models.DTOs.Employees;
using MyPracticeHub.Models.Enums;
using MyPracticeHub.Repositories.Implementations;
using MyPracticeHub.Services.Implementations;
using MyPracticeHub.Tests.Helpers;
using MyPracticeHub.Validators;

namespace MyPracticeHub.Tests.Unit;

public sealed class EmployeeServiceAndRepositoryTests
{
    [Fact]
    public void EmployeeValidator_RejectsInvalidPhoneAndNegativeSalary()
    {
        var validator = new CreateEmployeeDtoValidator();
        var dto = new CreateEmployeeDto
        {
            FullName = "Aarav Sharma",
            Email = "aarav@practicehub.dev",
            PhoneNumber = "abc",
            Department = "Engineering",
            Designation = "Developer",
            Salary = -500m,
            JoiningDate = DateTime.UtcNow.Date,
            Status = EmployeeStatus.Active
        };

        var result = validator.Validate(dto);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeDto.PhoneNumber));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeDto.Salary));
    }

    [Fact]
    public async Task EmployeeService_SupportsCrudSearchFilterAndDuplicateEmailCheck()
    {
        await using var context = TestDbContextFactory.CreateInMemoryContext();
        var repo = new EmployeeRepository(context);
        var service = new EmployeeService(repo);

        var e1 = await service.CreateAsync(new CreateEmployeeDto
        {
            FullName = "Priya Nair",
            Email = "priya@practicehub.dev",
            PhoneNumber = "+91 98111-22334",
            Department = "Engineering",
            Designation = "Backend Engineer",
            Salary = 110000m,
            JoiningDate = new DateTime(2024, 1, 15),
            Status = EmployeeStatus.Active
        });

        await service.CreateAsync(new CreateEmployeeDto
        {
            FullName = "Rohan Verma",
            Email = "rohan@practicehub.dev",
            PhoneNumber = "+91 97654-11223",
            Department = "QA",
            Designation = "QA Lead",
            Salary = 95000m,
            JoiningDate = new DateTime(2025, 2, 1),
            Status = EmployeeStatus.OnLeave
        });

        // Duplicate email must fail with ConflictException
        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(new CreateEmployeeDto
        {
            FullName = "Duplicate Person",
            Email = "PRIYA@practicehub.dev",
            PhoneNumber = "9876543210",
            Department = "Engineering",
            Designation = "Dev",
            Salary = 50000m,
            JoiningDate = DateTime.UtcNow.Date,
            Status = EmployeeStatus.Active
        }));

        // Search & Department filter
        var filtered = await service.GetPagedAsync(new EmployeeFilterQueryDto
        {
            Search = "priya",
            Department = "Engineering"
        });
        Assert.Single(filtered.Items);
        Assert.Equal("Priya Nair", filtered.Items[0].FullName);

        // Update
        var updated = await service.UpdateAsync(e1.Id, new UpdateEmployeeDto
        {
            FullName = "Priya Nair Updated",
            Email = "priya@practicehub.dev",
            PhoneNumber = "+91 98111-22334",
            Department = "Engineering",
            Designation = "Staff Engineer",
            Salary = 135000m,
            JoiningDate = e1.JoiningDate,
            Status = EmployeeStatus.Active
        });
        Assert.Equal("Staff Engineer", updated.Designation);
        Assert.Equal(135000m, updated.Salary);

        // Summary counts
        var summary = await service.GetSummaryAsync();
        Assert.Equal(2, summary.TotalCount);
        Assert.Equal(1, summary.ActiveCount);
        Assert.Equal(1, summary.OnLeaveCount);

        // Delete & 404 check
        await service.DeleteAsync(e1.Id);
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetByIdAsync(e1.Id));
    }
}
