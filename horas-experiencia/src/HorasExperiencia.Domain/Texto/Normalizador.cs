using System.Globalization;
using System.Text;

namespace HorasExperiencia.Domain.Texto;

public static class Normalizador
{
    public static string SemAcentos(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return string.Empty;
        }

        var formD = valor.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(formD.Length);

        foreach (var caractere in formD)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(caractere);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
    }

    public static bool Equivale(string? a, string? b) => SemAcentos(a) == SemAcentos(b);
}
