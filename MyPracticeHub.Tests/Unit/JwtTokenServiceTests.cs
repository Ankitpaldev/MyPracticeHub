using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using MyPracticeHub.Helpers;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Services.Implementations;

namespace MyPracticeHub.Tests.Unit;

public sealed class JwtTokenServiceTests
{
    [Fact]
    public void GenerateToken_IncludesExpectedClaimsAndExpiration()
    {
        var settings = Options.Create(new JwtSettings
        {
            SecretKey = "UnitTest_Jwt_SecretKey_WithEnoughLength_2026!@#",
            Issuer = "MyPracticeHubTest",
            Audience = "MyPracticeHubTestAudience",
            ExpirationInMinutes = 60
        });

        var tokenService = new JwtTokenService(settings);
        var user = new ApplicationUser
        {
            Id = "user-123",
            Email = "dev@practicehub.dev",
            FullName = "Dev User"
        };

        var (token, expiresAtUtc) = tokenService.GenerateToken(user, new List<string> { AppConstants.Roles.User, AppConstants.Roles.Admin });

        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.True(expiresAtUtc > DateTime.UtcNow.AddMinutes(50));

        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal("MyPracticeHubTest", parsed.Issuer);
        Assert.Contains(parsed.Audiences, a => a == "MyPracticeHubTestAudience");
        Assert.Contains(parsed.Claims, c => c.Type == ClaimTypes.NameIdentifier && c.Value == "user-123");
        Assert.Contains(parsed.Claims, c => c.Type == ClaimTypes.Role && c.Value == AppConstants.Roles.Admin);
    }
}
