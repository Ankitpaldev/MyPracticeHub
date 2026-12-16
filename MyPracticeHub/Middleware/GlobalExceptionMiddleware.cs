using System.Diagnostics;
using System.Text.Json;
using MyPracticeHub.Helpers;
using MyPracticeHub.Models.DTOs.Common;

namespace MyPracticeHub.Middleware;

/// <summary>
/// Catches unhandled exceptions across both API and MVC pipelines.
/// Returns structured JSON for /api/* requests and redirects to /Home/Error for browser UI requests.
/// </summary>
public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var traceId = Activity.Current?.Id ?? context.TraceIdentifier;
            _logger.LogError(ex, "Unhandled exception for {Method} {Path} (TraceId: {TraceId})",
                context.Request.Method, context.Request.Path, traceId);

            if (context.Response.HasStarted)
                throw;

            var (statusCode, message) = ex switch
            {
                AppException appEx => (appEx.StatusCode, appEx.Message),
                UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Unauthorized access."),
                _ => (StatusCodes.Status500InternalServerError,
                    _environment.IsDevelopment() ? ex.Message : "An unexpected error occurred. Please try again later.")
            };

            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.Clear();
                context.Response.StatusCode = statusCode;
                context.Response.ContentType = "application/json";

                var payload = ApiResponse<object>.Fail(message, new[] { message }, traceId);
                await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
                return;
            }

            context.Response.Clear();
            context.Response.StatusCode = statusCode;
            context.Response.Redirect($"/Home/Error?statusCode={statusCode}");
        }
    }
}
