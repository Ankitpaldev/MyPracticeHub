using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MyPracticeHub.Models.DTOs.Common;

namespace MyPracticeHub.Filters;

/// <summary>
/// Action filter that runs FluentValidation validators against API request DTOs
/// and formats errors into a consistent ApiResponse envelope.
/// </summary>
public sealed class ValidationFilter : IAsyncActionFilter
{
    private readonly IServiceProvider _serviceProvider;

    public ValidationFilter(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // Only apply JSON envelope validation filter on API routes.
        if (!context.HttpContext.Request.Path.StartsWithSegments("/api"))
        {
            await next();
            return;
        }

        var errors = new List<string>();

        if (!context.ModelState.IsValid)
        {
            errors.AddRange(context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid input." : e.ErrorMessage));
        }

        foreach (var arg in context.ActionArguments.Values)
        {
            if (arg is null) continue;

            var validatorType = typeof(IValidator<>).MakeGenericType(arg.GetType());
            if (_serviceProvider.GetService(validatorType) is IValidator validator)
            {
                var validationContext = new ValidationContext<object>(arg);
                var result = await validator.ValidateAsync(validationContext, context.HttpContext.RequestAborted);
                if (!result.IsValid)
                {
                    errors.AddRange(result.Errors.Select(e => e.ErrorMessage));
                }
            }
        }

        if (errors.Count > 0)
        {
            var distinctErrors = errors.Distinct().ToList();
            context.Result = new BadRequestObjectResult(
                ApiResponse<object>.Fail("Validation failed.", distinctErrors, context.HttpContext.TraceIdentifier));
            return;
        }

        await next();
    }
}
