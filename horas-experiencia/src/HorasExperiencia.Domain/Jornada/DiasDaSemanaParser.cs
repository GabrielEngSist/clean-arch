using HorasExperiencia.Domain.Texto;

namespace HorasExperiencia.Domain.Jornada;

public static class DiasDaSemanaParser
{
    private static readonly Dictionary<string, DayOfWeek> Mapa = new(StringComparer.OrdinalIgnoreCase)
    {
        ["domingo"] = DayOfWeek.Sunday,
        ["dom"] = DayOfWeek.Sunday,
        ["sunday"] = DayOfWeek.Sunday,
        ["sun"] = DayOfWeek.Sunday,
        ["0"] = DayOfWeek.Sunday,
        ["segunda"] = DayOfWeek.Monday,
        ["segunda-feira"] = DayOfWeek.Monday,
        ["seg"] = DayOfWeek.Monday,
        ["monday"] = DayOfWeek.Monday,
        ["mon"] = DayOfWeek.Monday,
        ["1"] = DayOfWeek.Monday,
        ["terca"] = DayOfWeek.Tuesday,
        ["terça"] = DayOfWeek.Tuesday,
        ["terca-feira"] = DayOfWeek.Tuesday,
        ["terça-feira"] = DayOfWeek.Tuesday,
        ["ter"] = DayOfWeek.Tuesday,
        ["tuesday"] = DayOfWeek.Tuesday,
        ["tue"] = DayOfWeek.Tuesday,
        ["2"] = DayOfWeek.Tuesday,
        ["quarta"] = DayOfWeek.Wednesday,
        ["quarta-feira"] = DayOfWeek.Wednesday,
        ["qua"] = DayOfWeek.Wednesday,
        ["wednesday"] = DayOfWeek.Wednesday,
        ["wed"] = DayOfWeek.Wednesday,
        ["3"] = DayOfWeek.Wednesday,
        ["quinta"] = DayOfWeek.Thursday,
        ["quinta-feira"] = DayOfWeek.Thursday,
        ["qui"] = DayOfWeek.Thursday,
        ["thursday"] = DayOfWeek.Thursday,
        ["thu"] = DayOfWeek.Thursday,
        ["4"] = DayOfWeek.Thursday,
        ["sexta"] = DayOfWeek.Friday,
        ["sexta-feira"] = DayOfWeek.Friday,
        ["sex"] = DayOfWeek.Friday,
        ["friday"] = DayOfWeek.Friday,
        ["fri"] = DayOfWeek.Friday,
        ["5"] = DayOfWeek.Friday,
        ["sabado"] = DayOfWeek.Saturday,
        ["sábado"] = DayOfWeek.Saturday,
        ["sab"] = DayOfWeek.Saturday,
        ["saturday"] = DayOfWeek.Saturday,
        ["sat"] = DayOfWeek.Saturday,
        ["6"] = DayOfWeek.Saturday
    };

    public static IReadOnlySet<DayOfWeek>? Interpretar(string? texto, IReadOnlyList<string>? lista)
    {
        var dias = new HashSet<DayOfWeek>();

        if (lista is { Count: > 0 })
        {
            foreach (var item in lista)
            {
                AdicionarToken(item, dias);
            }
        }

        if (!string.IsNullOrWhiteSpace(texto))
        {
            var preparado = Normalizador.SemAcentos(texto)
                .Replace(" a ", "-", StringComparison.Ordinal)
                .Replace(" ate ", "-", StringComparison.Ordinal)
                .Replace(" até ", "-", StringComparison.Ordinal);

            if (preparado is "uteis" or "dias uteis" or "util" or "weekdays" or "business days")
            {
                return new HashSet<DayOfWeek>
                {
                    DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday
                };
            }

            foreach (var token in Separar(preparado))
            {
                if (token.Contains('-', StringComparison.Ordinal) && !token.StartsWith('-'))
                {
                    var faixa = token.Split('-', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                    if (faixa.Length == 2 &&
                        TentarMapear(faixa[0], out var inicio) &&
                        TentarMapear(faixa[1], out var fim))
                    {
                        foreach (var dia in EnumerarFaixa(inicio, fim))
                        {
                            dias.Add(dia);
                        }

                        continue;
                    }
                }

                AdicionarToken(token, dias);
            }
        }

        return dias.Count == 0 ? null : dias;
    }

    public static string Descrever(IReadOnlySet<DayOfWeek> dias)
    {
        var nomes = new[]
        {
            (DayOfWeek.Monday, "segunda"),
            (DayOfWeek.Tuesday, "terça"),
            (DayOfWeek.Wednesday, "quarta"),
            (DayOfWeek.Thursday, "quinta"),
            (DayOfWeek.Friday, "sexta"),
            (DayOfWeek.Saturday, "sábado"),
            (DayOfWeek.Sunday, "domingo")
        };

        return string.Join(", ", nomes.Where(x => dias.Contains(x.Item1)).Select(x => x.Item2));
    }

    private static IEnumerable<string> Separar(string texto)
    {
        return texto.Split([',', ';', '/', '|', ' '], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }

    private static void AdicionarToken(string token, HashSet<DayOfWeek> dias)
    {
        if (TentarMapear(token, out var dia))
        {
            dias.Add(dia);
        }
    }

    private static bool TentarMapear(string token, out DayOfWeek dia)
    {
        var chave = Normalizador.SemAcentos(token).Replace(".", "");
        return Mapa.TryGetValue(chave, out dia);
    }

    private static IEnumerable<DayOfWeek> EnumerarFaixa(DayOfWeek inicio, DayOfWeek fim)
    {
        var atual = inicio;
        yield return atual;
        var guard = 0;
        while (atual != fim && guard++ < 8)
        {
            atual = (DayOfWeek)(((int)atual + 1) % 7);
            yield return atual;
        }
    }
}
