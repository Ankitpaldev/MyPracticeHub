using System.Text.RegularExpressions;

namespace MyPracticeHub.Helpers;

public static partial class SlugHelper
{
    public static string GenerateSlug(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        var normalized = input.Trim().ToLowerInvariant()
            .Replace("&", "and")
            .Replace("+", "plus")
            .Replace("#", "sharp");

        normalized = NonAlphaNumericRegex().Replace(normalized, "-");
        normalized = MultiDashRegex().Replace(normalized, "-").Trim('-');
        return normalized;
    }

    [GeneratedRegex("[^a-z0-9-]+")]
    private static partial Regex NonAlphaNumericRegex();

    [GeneratedRegex("-{2,}")]
    private static partial Regex MultiDashRegex();
}
