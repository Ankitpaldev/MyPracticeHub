using FluentValidation;
using MyPracticeHub.Models.DTOs.Employees;

namespace MyPracticeHub.Validators;

public sealed class CreateEmployeeDtoValidator : AbstractValidator<CreateEmployeeDto>
{
    public CreateEmployeeDtoValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MinimumLength(2).MaximumLength(120);

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email address is required.")
            .EmailAddress().WithMessage("Please enter a valid email address.")
            .MaximumLength(150);

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("Phone number is required.")
            .Matches(@"^\+?[0-9\s\-\(\)]{7,20}$")
            .WithMessage("Please enter a valid phone number (7 to 20 digits/characters).")
            .MaximumLength(20);

        RuleFor(x => x.Department)
            .NotEmpty().WithMessage("Department is required.")
            .MaximumLength(80);

        RuleFor(x => x.Designation)
            .NotEmpty().WithMessage("Designation is required.")
            .MaximumLength(100);

        RuleFor(x => x.Salary)
            .InclusiveBetween(0m, 10_000_000m)
            .WithMessage("Salary must be between 0 and 10,000,000.");

        RuleFor(x => x.JoiningDate)
            .NotEmpty().WithMessage("Joining date is required.")
            .LessThanOrEqualTo(_ => DateTime.UtcNow.Date.AddYears(1))
            .WithMessage("Joining date cannot be more than 1 year in the future.");

        RuleFor(x => x.Status).IsInEnum();
    }
}

public sealed class UpdateEmployeeDtoValidator : AbstractValidator<UpdateEmployeeDto>
{
    public UpdateEmployeeDtoValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MinimumLength(2).MaximumLength(120);

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email address is required.")
            .EmailAddress().WithMessage("Please enter a valid email address.")
            .MaximumLength(150);

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("Phone number is required.")
            .Matches(@"^\+?[0-9\s\-\(\)]{7,20}$")
            .WithMessage("Please enter a valid phone number (7 to 20 digits/characters).")
            .MaximumLength(20);

        RuleFor(x => x.Department)
            .NotEmpty().WithMessage("Department is required.")
            .MaximumLength(80);

        RuleFor(x => x.Designation)
            .NotEmpty().WithMessage("Designation is required.")
            .MaximumLength(100);

        RuleFor(x => x.Salary)
            .InclusiveBetween(0m, 10_000_000m)
            .WithMessage("Salary must be between 0 and 10,000,000.");

        RuleFor(x => x.JoiningDate)
            .NotEmpty().WithMessage("Joining date is required.")
            .LessThanOrEqualTo(_ => DateTime.UtcNow.Date.AddYears(1))
            .WithMessage("Joining date cannot be more than 1 year in the future.");

        RuleFor(x => x.Status).IsInEnum();
    }
}
