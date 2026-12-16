using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Extensions;
using MyPracticeHub.Models.DTOs.Common;

namespace MyPracticeHub.Controllers.API;

/// <summary>
/// Base controller for all REST API endpoints.
/// Enforces JWT Bearer authentication by default so API routes never redirect to MVC login pages.
/// </summary>
[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[Produces("application/json")]
public abstract class BaseApiController : ControllerBase
{
    protected string CurrentUserId => User.GetUserId();
    protected bool IsCurrentUserAdmin => User.IsAdmin();

    protected IActionResult OkResponse<T>(T data, string message = "Request completed successfully.") =>
        Ok(ApiResponse<T>.Ok(data, message));

    protected IActionResult CreatedResponse<T>(string actionName, object routeValues, T data, string message = "Resource created successfully.") =>
        CreatedAtAction(actionName, routeValues, ApiResponse<T>.Ok(data, message));
}
