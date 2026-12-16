using MyPracticeHub.Models.DTOs.Auth;
using MyPracticeHub.Models.DTOs.Categories;
using MyPracticeHub.Models.DTOs.Projects;
using MyPracticeHub.Models.Enums;
using MyPracticeHub.Validators;

namespace MyPracticeHub.Tests.Unit;

public sealed class ValidatorTests
{
    [Fact]
    public void CreateProjectValidator_Rejects_InvalidDateRange()
    {
        var validator = new CreateProjectDtoValidator();
        var dto = new CreateProjectDto
        {
            Name = "Valid Project Name",
            Description = "Detailed valid description for practice project.",
            CategoryId = 1,
            DifficultyLevel = DifficultyLevel.Intermediate,
            Status = ProjectStatus.InProgress,
            ProgressPercentage = 50,
            StartDate = new DateTime(2026, 5, 10),
            EndDate = new DateTime(2026, 5, 1)
        };

        var result = validator.Validate(dto);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateProjectDto.EndDate));
    }

    [Fact]
    public void CreateProjectValidator_Accepts_ValidPayload()
    {
        var validator = new CreateProjectDtoValidator();
        var dto = new CreateProjectDto
        {
            Name = "EF Core Pagination Lab",
            Description = "Practice efficient paging and sorting queries with EF Core.",
            CategoryId = 4,
            DifficultyLevel = DifficultyLevel.Intermediate,
            Status = ProjectStatus.InProgress,
            ProgressPercentage = 40,
            RepositoryUrl = "https://github.com/example/repo"
        };

        var result = validator.Validate(dto);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void ChangePasswordValidator_Enforces_ComplexityRules()
    {
        var validator = new ChangePasswordDtoValidator();
        var dto = new ChangePasswordDto
        {
            CurrentPassword = "OldPassword1",
            NewPassword = "weak",
            ConfirmNewPassword = "weak"
        };

        var result = validator.Validate(dto);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ChangePasswordDto.NewPassword));
    }

    [Fact]
    public void RegisterValidator_Rejects_MismatchedConfirmPassword()
    {
        var validator = new RegisterRequestDtoValidator();
        var dto = new RegisterRequestDto
        {
            FullName = "Test Developer",
            Email = "test@practicehub.dev",
            Password = "Password1",
            ConfirmPassword = "Password2"
        };

        var result = validator.Validate(dto);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequestDto.ConfirmPassword));
    }

    [Fact]
    public void CreateCategoryValidator_Rejects_ShortName()
    {
        var validator = new CreateCategoryDtoValidator();
        var dto = new CreateCategoryDto { Name = "A" };

        var result = validator.Validate(dto);
        Assert.False(result.IsValid);
    }
}
