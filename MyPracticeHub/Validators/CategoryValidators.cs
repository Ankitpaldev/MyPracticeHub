using FluentValidation;
using MyPracticeHub.Models.DTOs.Categories;

namespace MyPracticeHub.Validators;

public sealed class CreateCategoryDtoValidator : AbstractValidator<CreateCategoryDto>
{
    public CreateCategoryDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MinimumLength(2).MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.IconClass).NotEmpty().MaximumLength(60);
        RuleFor(x => x.ColorHex).NotEmpty().MaximumLength(20);
    }
}

public sealed class UpdateCategoryDtoValidator : AbstractValidator<UpdateCategoryDto>
{
    public UpdateCategoryDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MinimumLength(2).MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.IconClass).MaximumLength(60);
        RuleFor(x => x.ColorHex).MaximumLength(20);
    }
}
