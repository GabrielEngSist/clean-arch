using System.Globalization;
using System.Text;

namespace Dev.Time.Tracker.Domain.Text;

public static class Normalizer
{
    public static string RemoveAccents(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var formD = value.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(formD.Length);

        foreach (var character in formD)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
    }

    public static bool EqualsNormalized(string? a, string? b) => RemoveAccents(a) == RemoveAccents(b);
}
