using System.Globalization;
using System.Text;

namespace TruffleBites.Core.Services;

public static class TextSearch
{
    // Letters that don't split into "letter + accent mark", but that most people type as the plain letter.
    private static readonly Dictionary<char, string> Special = new()
    {
        ['ø'] = "o",
        ['Ø'] = "o",
        ['æ'] = "ae",
        ['Æ'] = "ae",
        ['œ'] = "oe",
        ['Œ'] = "oe",
        ['ß'] = "ss",
        ['đ'] = "d",
        ['Đ'] = "d",
        ['ð'] = "d",
        ['Ð'] = "d",
        ['ł'] = "l",
        ['Ł'] = "l",
        ['þ'] = "th",
        ['Þ'] = "th",
        ['ı'] = "i"
    };

    /// <summary>Lower-case text without accents, so "Amélie" becomes "amelie".</summary>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return "";

        var decomposed = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                continue; // the accent itself

            if (Special.TryGetValue(c, out var replacement))
                builder.Append(replacement);
            else
                builder.Append(char.ToLowerInvariant(c));
        }

        return builder.ToString();
    }

    /// <summary>Case- and accent-insensitive, in both directions: "amelie" finds "Amélie" and vice versa.</summary>
    public static bool Contains(string? haystack, string? needle) =>
        Normalize(haystack).Contains(Normalize(needle), StringComparison.Ordinal);
}