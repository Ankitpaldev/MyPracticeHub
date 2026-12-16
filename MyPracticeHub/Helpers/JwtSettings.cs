namespace MyPracticeHub.Helpers;

/// <summary>
/// Strongly-typed configuration options bound from the "JwtSettings" section in appsettings.json.
/// </summary>
public sealed class JwtSettings
{
    public const string SectionName = "JwtSettings";

    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpirationInMinutes { get; set; } = 120;
}
