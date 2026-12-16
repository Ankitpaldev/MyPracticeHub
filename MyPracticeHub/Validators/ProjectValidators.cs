using FluentValidation;
using MyPracticeHub.Models.DTOs.Projects;

namespace MyPracticeHub.Validators;

public sealed class CreateProjectDtoValidator : AbstractValidator<CreateProjectDto>
{
    public CreateProjectDtoValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().MinimumLength(3).MaximumLength(150);

        RuleFor(x => x.Description)
            .NotEmpty().MinimumLength(10).MaximumLength(2000);

        RuleFor(x => x.CategoryId)
            .GreaterThan(0).WithMessage("Please select a valid category.");

        RuleFor(x => x.DifficultyLevel).IsInEnum();
        RuleFor(x => x.Status).IsInEnum();

        RuleFor(x => x.ProgressPercentage)
            .InclusiveBetween(0, 100);

        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate!.Value)
            .When(x => x.StartDate.HasValue && x.EndDate.HasValue)
            .WithMessage("Completion date cannot be earlier than start date.");

        RuleFor(x => x.RepositoryUrl)
            .Must(BeValidHttpUrl).When(x => !string.IsNullOrWhiteSpace(x.RepositoryUrl))
            .WithMessage("RepositoryUrl must be a valid HTTP/HTTPS URL.");

        RuleFor(x => x.DemoUrl)
            .Must(BeValidHttpUrl).When(x => !string.IsNullOrWhiteSpace(x.DemoUrl))
            .WithMessage("DemoUrl must be a valid HTTP/HTTPS URL.");
    }

    private static bool BeValidHttpUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}

public sealed class UpdateProjectDtoValidator : AbstractValidator<UpdateProjectDto>
{
    public UpdateProjectDtoValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().MinimumLength(3).MaximumLength(150);

        RuleFor(x => x.Description)
            .NotEmpty().MinimumLength(10).MaximumLength(2000);

        RuleFor(x => x.CategoryId).GreaterThan(0);
        RuleFor(x => x.DifficultyLevel).IsInEnum();
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.ProgressPercentage).InclusiveBetween(0, 100);

        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate!.Value)
            .When(x => x.StartDate.HasValue && x.EndDate.HasValue)
            .WithMessage("Completion date cannot be earlier than start date.");
    }
}

public sealed class UpdateProjectStatusDtoValidator : AbstractValidator<UpdateProjectStatusDto>
{
    public UpdateProjectStatusDtoValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.ProgressPercentage)
            .InclusiveBetween(0, 100)
            .When(x => x.ProgressPercentage.HasValue);
    }
}

public sealed class AddTechnologyDtoValidator : AbstractValidator<AddTechnologyDto>
{
    public AddTechnologyDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Version).MaximumLength(40);
        RuleFor(x => x.CategoryTag).MaximumLength(50);
    }
}

public sealed class CreateProjectNoteDtoValidator : AbstractValidator<CreateProjectNoteDto>
{
    public CreateProjectNoteDtoValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MinimumLength(2).MaximumLength(150);
        RuleFor(x => x.Content).NotEmpty().MinimumLength(3).MaximumLength(4000);
        RuleFor(x => x.NoteType).IsInEnum();
    }
}
