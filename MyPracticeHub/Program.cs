using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Data.Seed;
using MyPracticeHub.Extensions;
using MyPracticeHub.Filters;
using MyPracticeHub.Helpers;
using MyPracticeHub.Middleware;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Validators;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

try
{
    Log.Information("Starting MyPracticeHub web application...");

    // 2. Register Database, Identity + Dual Auth (Cookie & JWT), Repositories, Services, and Swagger
    builder.Services.AddDatabaseServices(builder.Configuration);
    builder.Services.AddAuthenticationAndAuthorization(builder.Configuration);
    builder.Services.AddApplicationServices();
    builder.Services.AddBackgroundJobServices(builder.Configuration);
    builder.Services.AddSwaggerDocumentation();

    // 3. Register FluentValidation validators
    builder.Services.AddValidatorsFromAssemblyContaining<CreateProjectDtoValidator>();

    // 4. Register MVC Controllers + Razor Views + Global API ValidationFilter
    builder.Services.AddControllersWithViews(options =>
    {
        options.Filters.Add<ValidationFilter>();
    })
    .AddRazorOptions(options =>
    {
        options.ViewLocationExpanders.Add(new ModuleViewLocationExpander());
    });

    // Standardize automatic [ApiController] model binding errors into ApiResponse<object>
    builder.Services.Configure<ApiBehaviorOptions>(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid request payload." : e.ErrorMessage)
                .Distinct()
                .ToList();

            return new BadRequestObjectResult(
                ApiResponse<object>.Fail("Validation failed.", errors, context.HttpContext.TraceIdentifier));
        };
    });

    var app = builder.Build();

    // 5. Apply EF Core Migrations & Seed Initial Data on Startup
    await DbSeeder.SeedAsync(app.Services);

    // 6. Configure Middleware Pipeline (order matters!)
    app.UseMiddleware<GlobalExceptionMiddleware>();
    app.UseMiddleware<RequestLoggingMiddleware>();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "MyPracticeHub API v1");
            options.RoutePrefix = "swagger";
        });
    }
    else
    {
        app.UseHsts();
        app.UseHttpsRedirection();
    }

    // Render friendly error view for non-API 404/403 status codes
    app.UseStatusCodePages(context =>
    {
        if (!context.HttpContext.Request.Path.StartsWithSegments("/api") &&
            !context.HttpContext.Request.Path.StartsWithSegments("/Home/Error") &&
            !context.HttpContext.Response.HasStarted)
        {
            var code = context.HttpContext.Response.StatusCode;
            context.HttpContext.Response.Redirect($"/Home/Error?statusCode={code}");
        }
        return Task.CompletedTask;
    });

    app.UseStaticFiles();

    app.UseRouting();

    app.UseAuthentication();
    app.UseAuthorization();

    // Area route (e.g., /Admin/Admin/Index)
    app.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Admin}/{action=Index}/{id?}");

    // Default MVC route
    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}");

    // Attribute-routed API controllers (/api/*)
    app.MapControllers();

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "MyPracticeHub terminated unexpectedly during startup.");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
