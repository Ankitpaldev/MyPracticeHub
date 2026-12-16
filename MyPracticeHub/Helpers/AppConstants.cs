namespace MyPracticeHub.Helpers;

/// <summary>
/// Application-wide constants for roles, authentication schemes, and defaults.
/// </summary>
public static class AppConstants
{
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string User = "User";
    }

    public static class AuthSchemes
    {
        public const string JwtBearer = "Bearer";
    }

    public static class Pagination
    {
        public const int DefaultPageNumber = 1;
        public const int DefaultPageSize = 10;
        public const int MaxPageSize = 50;
    }
}
