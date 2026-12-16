using System.Security.Claims;
using MyPracticeHub.Helpers;

namespace MyPracticeHub.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static string GetUserId(this ClaimsPrincipal principal) =>
        principal.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException("User identifier claim is missing.");

    public static bool IsAdmin(this ClaimsPrincipal principal) =>
        principal.IsInRole(AppConstants.Roles.Admin);
}
