using System.Globalization;
using System.Text;

namespace PlayerService.Domain.ValueObjects;

/// <summary>
/// A player's full legal name. <see cref="First"/> and <see cref="Last"/> are required;
/// <see cref="Middle"/> and <see cref="Suffix"/> are optional.
/// </summary>
public record FullName
{
    public const int MaxComponentLength = 128;

    public FullName(string first, string last, string? middle = null, string? suffix = null)
    {
        if (string.IsNullOrWhiteSpace(first))
            throw new DomainException("Player first name must not be empty.");
        if (string.IsNullOrWhiteSpace(last))
            throw new DomainException("Player last name must not be empty.");
        if (first.Length > MaxComponentLength || last.Length > MaxComponentLength)
            throw new DomainException($"Player name components must not exceed {MaxComponentLength} characters.");
        if (middle is { Length: > MaxComponentLength })
            throw new DomainException($"Player name components must not exceed {MaxComponentLength} characters.");
        if (suffix is { Length: > MaxComponentLength })
            throw new DomainException($"Player name components must not exceed {MaxComponentLength} characters.");

        First = first.Trim();
        Last = last.Trim();
        Middle = string.IsNullOrWhiteSpace(middle) ? null : middle.Trim();
        Suffix = string.IsNullOrWhiteSpace(suffix) ? null : suffix.Trim();
    }

    public string First { get; }
    public string Last { get; }
    public string? Middle { get; }
    public string? Suffix { get; }

    /// <summary>"First [Middle] Last[, Suffix]" — the canonical display form.</summary>
    public string Display
    {
        get
        {
            var sb = new StringBuilder(First);
            if (Middle is not null) sb.Append(' ').Append(Middle);
            sb.Append(' ').Append(Last);
            if (Suffix is not null) sb.Append(' ').Append(Suffix);
            return sb.ToString();
        }
    }

    /// <summary>Lowercased, accent-stripped, whitespace-collapsed form for fuzzy matching.</summary>
    public string Normalized => NameNormalization.Normalize(Display);

    public override string ToString() => Display;
}

/// <summary>
/// Shared normalization helper used for both <see cref="FullName"/> and player aliases.
/// Lowercases, removes diacritics, strips punctuation, and collapses whitespace.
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
