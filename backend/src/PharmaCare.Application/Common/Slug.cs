using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace PharmaCare.Application.Common;

/// <summary>
/// Produces URL friendly identifiers such as "cold-flu" from display names.
/// </summary>
public static partial class Slug
{
    public static string From(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var normalized = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);

        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        var withoutDiacritics = builder.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        var slug = NonAlphanumeric().Replace(withoutDiacritics, "-").Trim('-');

        return CollapseDashes().Replace(slug, "-");
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlphanumeric();

    [GeneratedRegex("-{2,}")]
    private static partial Regex CollapseDashes();
}
