using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyPracticeHub.Helpers;
using MyPracticeHub.Models.DTOs.Common;

namespace MyPracticeHub.Controllers.API.Ecommerce;

/// <summary>
/// Base controller for E-Commerce REST API endpoints.
/// Accepts both Identity Cookie sessions (for browser jQuery AJAX) and JWT Bearer tokens (for Swagger/API clients).
/// </summary>
[ApiController]
[Authorize(AuthenticationSchemes = "Identity.Application," + JwtBearerDefaults.AuthenticationScheme)]
[Produces("application/json")]
public abstract class EcommerceApiBaseController : ControllerBase
{
    public const string GuestCartCookieName = "MyPracticeHub.GuestCart";

    protected string? TryGetUserId() =>
        User.Identity?.IsAuthenticated == true
            ? User.FindFirstValue(ClaimTypes.NameIdentifier)
            : null;

    protected string CurrentUserId =>
        TryGetUserId() ?? throw new UnauthorizedAccessException("User identifier claim is missing.");

    protected bool IsCurrentUserAdmin => User.IsInRole(AppConstants.Roles.Admin);

    protected string? GetGuestCartToken() =>
        Request.Cookies.TryGetValue(GuestCartCookieName, out var token) && !string.IsNullOrWhiteSpace(token)
            ? token
            : null;

    protected string GetOrCreateGuestCartToken()
    {
        var existing = GetGuestCartToken();
        if (!string.IsNullOrEmpty(existing))
            return existing;

        var newToken = Guid.NewGuid().ToString("N");
        Response.Cookies.Append(GuestCartCookieName, newToken, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddDays(14)
        });
        return newToken;
    }

    protected async Task<bool> ValidateCookieAntiforgeryAsync(IAntiforgery antiforgery)
    {
        var authHeader = Request.Headers.Authorization.ToString();
        if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return true;

        try
        {
            await antiforgery.ValidateRequestAsync(HttpContext);
            return true;
        }
        catch (AntiforgeryValidationException)
        {
            return false;
        }
    }

    protected IActionResult AntiforgeryBadRequest() =>
        BadRequest(ApiResponse<object>.Fail("Invalid or missing anti-forgery token."));

    protected IActionResult OkResponse<T>(T data, string message = "Request completed successfully.") =>
        Ok(ApiResponse<T>.Ok(data, message));
}
