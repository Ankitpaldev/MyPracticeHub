using System.Text.Json;
using FluentValidation;
using MyPracticeHub.Models.DTOs.Jobs;
using MyPracticeHub.Services.BackgroundJobs.Abstractions;

namespace MyPracticeHub.Validators;

public sealed class SubmitJobDtoValidator : AbstractValidator<SubmitJobDto>
{
    public SubmitJobDtoValidator(IBackgroundJobHandlerRegistry handlerRegistry)
    {
        RuleFor(x => x.JobType)
            .NotEmpty().WithMessage("JobType is required.")
            .MaximumLength(120).WithMessage("JobType cannot exceed 120 characters.")
            .Must(jobType => handlerRegistry.TryGetCanonicalJobType(jobType, out _))
            .WithMessage(x => $"Unsupported job type '{x.JobType}'.");

        RuleFor(x => x.Priority)
            .InclusiveBetween(0, 100)
            .WithMessage("Priority must be between 0 and 100.");

        RuleFor(x => x.MaxRetries)
            .InclusiveBetween(0, 20)
            .When(x => x.MaxRetries.HasValue)
            .WithMessage("MaxRetries must be between 0 and 20.");

        RuleFor(x => x.CorrelationId)
            .MaximumLength(64)
            .When(x => !string.IsNullOrWhiteSpace(x.CorrelationId))
            .WithMessage("CorrelationId cannot exceed 64 characters.");

        RuleFor(x => x.IdempotencyKey)
            .MaximumLength(128)
            .When(x => !string.IsNullOrWhiteSpace(x.IdempotencyKey))
            .WithMessage("IdempotencyKey cannot exceed 128 characters.");

        RuleFor(x => x.Payload)
            .Must(BeValidJsonObjectOrNull)
            .WithMessage("Payload must be a valid JSON object.");
    }

    private static bool BeValidJsonObjectOrNull(JsonElement? payload)
    {
        if (!payload.HasValue ||
            payload.Value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
        {
            return true;
        }

        if (payload.Value.ValueKind == JsonValueKind.Object)
            return true;

        if (payload.Value.ValueKind == JsonValueKind.String)
        {
            var raw = payload.Value.GetString();
            if (string.IsNullOrWhiteSpace(raw))
                return true;

            try
            {
                using var doc = JsonDocument.Parse(raw);
                return doc.RootElement.ValueKind == JsonValueKind.Object;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        return false;
    }
}
