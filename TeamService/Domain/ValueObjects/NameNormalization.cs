using System.Globalization;
using System.Text;

namespace TeamService.Domain.ValueObjects;

/// <summary>
/// Shared normalization helper for team aliases. Lowercases, removes diacritics,
/// strips punctuation, and collapses whitespace. Used to produce the
/// <c>NormalizedValue</c> field on <see cref="TeamService.Domain.Team.TeamAlias"/>
/// for uniqueness checks and fuzzy matching.
/// </summary>
public static class NameNormalization
{
    public static string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;

        var decomposed = value.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        var lastWasSpace = true;

        foreach (var c in decomposed)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(c);
            if (category == UnicodeCategory.NonSpacingMark) continue;

            if (char.IsLetterOrDigit(c))
            {
                sb.Append(char.ToLowerInvariant(c));
                lastWasSpace = false;
            }
            else if (char.IsWhiteSpace(c))
            {
                if (!lastWasSpace) sb.Append(' ');
                lastWasSpace = true;
            }
            // punctuation: drop entirely
        }

        return sb.ToString().Trim().Normalize(NormalizationForm.FormC);
    }
}
