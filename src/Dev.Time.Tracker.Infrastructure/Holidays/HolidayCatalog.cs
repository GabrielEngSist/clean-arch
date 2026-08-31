using System.Net.Http.Json;
using System.Text.Json.Serialization;

using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Domain.Calendar;
using Dev.Time.Tracker.Domain.Location;
using Dev.Time.Tracker.Domain.Text;

namespace Dev.Time.Tracker.Infrastructure.Holidays;

public sealed class HolidayCatalog : IHolidayCatalog
{
    private readonly IHttpClientFactory _httpClientFactory;

    public HolidayCatalog(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<HolidayQueryResult> QueryAsync(
        Workplace? workplace,
        DateOnly start,
        DateOnly end,
        bool includeOptionalHolidays,
        IReadOnlyList<Holiday> extras,
        CancellationToken cancellationToken)
    {
        var holidays = extras.ToList();
        var warnings = new List<string>();
        var national = extras.Any(f => f.Scope is HolidayScope.National);
        var state = extras.Any(f => f.Scope is HolidayScope.State);
        var municipal = extras.Any(f => f.Scope is HolidayScope.Municipal);

        if (workplace?.CountryCode is "BR")
        {
            for (var year = start.Year; year <= end.Year; year++)
            {
                holidays.AddRange(BrazilCalendar.Get(year, workplace.StateCode, workplace.City, includeOptionalHolidays));
            }

            national = true;
            state = !string.IsNullOrWhiteSpace(workplace.StateCode);
            municipal = BrazilCalendar.IsCityInCatalog(workplace.City, workplace.StateCode);

            if (!string.IsNullOrWhiteSpace(workplace.City) && !municipal)
            {
                warnings.Add(
                    $"A cidade '{workplace.City}' não está no catálogo municipal interno. " +
                    "Nenhum feriado municipal foi inventado. Informe as datas locais se quiser descontá-las.");
            }

            if (string.IsNullOrWhiteSpace(workplace.StateCode))
            {
                warnings.Add("A UF brasileira não foi identificada; feriados estaduais não foram aplicados.");
            }
        }
        else if (workplace?.CountryCode is { Length: 2 } code)
        {
            var fetched = await FetchFromNagerAsync(code, workplace, start.Year, end.Year, warnings, cancellationToken);
            holidays.AddRange(fetched.Holidays);
            national = fetched.NationalCovered;
            state = fetched.StateCovered;
            municipal = false;

            if (!string.IsNullOrWhiteSpace(workplace.City))
            {
                warnings.Add(
                    $"Feriados municipais de '{workplace.City}' não são fornecidos automaticamente para {code}. " +
                    "Informe-os manualmente; nenhuma data municipal foi inventada.");
            }
        }
        else if (workplace is not null)
        {
            warnings.Add("O país do local não pôde ser resolvido para um calendário real. Feriados automáticos não foram aplicados.");
        }

        var inRange = holidays
            .Where(f => f.Date >= start && f.Date <= end)
            .GroupBy(f => (f.Date, f.Name, f.Scope, f.StateCode, f.City))
            .Select(g => g.First())
            .OrderBy(f => f.Date)
            .ToList();

        return new HolidayQueryResult(inRange, warnings, national, state, municipal);
    }

    private async Task<(List<Holiday> Holidays, bool NationalCovered, bool StateCovered)> FetchFromNagerAsync(
        string countryCode,
        Workplace workplace,
        int startYear,
        int endYear,
        List<string> warnings,
        CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient("NagerDate");
        var holidays = new List<Holiday>();
        var national = false;
        var state = false;

        for (var year = startYear; year <= endYear; year++)
        {
            try
            {
                var list = await client.GetFromJsonAsync<List<NagerHoliday>>(
                    $"PublicHolidays/{year}/{countryCode}",
                    cancellationToken);

                if (list is null)
                {
                    warnings.Add($"A API de feriados não retornou dados para {countryCode} em {year}.");
                    continue;
                }

                foreach (var item in list)
                {
                    if (!DateOnly.TryParse(item.Date, out var date))
                    {
                        continue;
                    }

                    var global = item.Global;
                    var counties = item.Counties ?? [];
                    if (global)
                    {
                        holidays.Add(new Holiday(date, item.LocalName ?? item.Name ?? "Feriado nacional", HolidayScope.National));
                        national = true;
                        continue;
                    }

                    if (counties.Count == 0)
                    {
                        holidays.Add(new Holiday(date, item.LocalName ?? item.Name ?? "Feriado", HolidayScope.National));
                        national = true;
                        continue;
                    }

                    if (BelongsToState(counties, workplace))
                    {
                        holidays.Add(new Holiday(
                            date,
                            item.LocalName ?? item.Name ?? "Feriado estadual",
                            HolidayScope.State,
                            workplace.StateCode ?? workplace.State));
                        state = true;
                    }
                }
            }
            catch (Exception ex)
            {
                warnings.Add($"Falha ao consultar o calendário público de {countryCode} em {year}: {ex.Message}");
            }
        }

        if (!national)
        {
            warnings.Add($"Não foi possível montar o calendário nacional de {countryCode} com datas reais neste ambiente.");
        }

        if (!string.IsNullOrWhiteSpace(workplace.State) && !state)
        {
            warnings.Add(
                $"A fonte pública utilizada não devolveu feriados estaduais aplicáveis a '{workplace.State}'. " +
                "Eles não foram inventados.");
        }

        return (holidays, national, state);
    }

    private static bool BelongsToState(IReadOnlyList<string> counties, Workplace workplace)
    {
        var candidates = new[] { workplace.StateCode, workplace.State }
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => Normalizer.RemoveAccents(x!))
            .ToArray();

        foreach (var county in counties)
        {
            var normalized = Normalizer.RemoveAccents(county);
            if (candidates.Any(c => normalized.Contains(c, StringComparison.Ordinal)))
            {
                return true;
            }
        }

        return false;
    }

    private sealed class NagerHoliday
    {
        [JsonPropertyName("date")]
        public string Date { get; set; } = "";

        [JsonPropertyName("localName")]
        public string? LocalName { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("global")]
        public bool Global { get; set; } = true;

        [JsonPropertyName("counties")]
        public List<string>? Counties { get; set; }
    }
}