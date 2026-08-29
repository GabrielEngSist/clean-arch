using Dev.Time.Tracker.Domain.Text;

namespace Dev.Time.Tracker.Domain.WorkSchedule;

public static class WeekdaysParser
{
    private static readonly Dictionary<string, DayOfWeek> Aliases = new(StringComparer.OrdinalIgnoreCase)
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

    public static IReadOnlySet<DayOfWeek>? Parse(string? text, IReadOnlyList<string>? list)
    {
        var days = new HashSet<DayOfWeek>();

        if (list is { Count: > 0 })
        {
            foreach (var item in list)
            {
                AddToken(item, days);
            }
        }

        if (!string.IsNullOrWhiteSpace(text))
        {
            var prepared = Normalizer.RemoveAccents(text)
                .Replace(" a ", "-", StringComparison.Ordinal)
                .Replace(" ate ", "-", StringComparison.Ordinal)
                .Replace(" até ", "-", StringComparison.Ordinal);

            if (prepared is "uteis" or "dias uteis" or "util" or "weekdays" or "business days")
            {
                return new HashSet<DayOfWeek>
                {
                    DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday
                };
            }

            foreach (var token in SplitTokens(prepared))
            {
                if (token.Contains('-', StringComparison.Ordinal) && !token.StartsWith('-'))
                {
                    var range = token.Split('-', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                    if (range.Length == 2 &&
                        TryMap(range[0], out var start) &&
                        TryMap(range[1], out var end))
                    {
                        foreach (var day in EnumerateRange(start, end))
                        {
                            days.Add(day);
                        }

                        continue;
                    }
                }

                AddToken(token, days);
            }
        }

        return days.Count == 0 ? null : days;
    }

    public static string Describe(IReadOnlySet<DayOfWeek> days)
    {
        var names = new[]
        {
            (DayOfWeek.Monday, "segunda"),
            (DayOfWeek.Tuesday, "terça"),
            (DayOfWeek.Wednesday, "quarta"),
            (DayOfWeek.Thursday, "quinta"),
            (DayOfWeek.Friday, "sexta"),
            (DayOfWeek.Saturday, "sábado"),
            (DayOfWeek.Sunday, "domingo")
        };

        return string.Join(", ", names.Where(x => days.Contains(x.Item1)).Select(x => x.Item2));
    }

    private static IEnumerable<string> SplitTokens(string text)
    {
        return text.Split([',', ';', '/', '|', ' '], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }

    private static void AddToken(string token, HashSet<DayOfWeek> days)
    {
        if (TryMap(token, out var day))
        {
            days.Add(day);
        }
    }

    private static bool TryMap(string token, out DayOfWeek day)
    {
        var key = Normalizer.RemoveAccents(token).Replace(".", "");
        return Aliases.TryGetValue(key, out day);
    }

    private static IEnumerable<DayOfWeek> EnumerateRange(DayOfWeek start, DayOfWeek end)
    {
        var current = start;
        yield return current;
        var guard = 0;
        while (current != end && guard++ < 8)
        {
            current = (DayOfWeek)(((int)current + 1) % 7);
            yield return current;
        }
    }
}
