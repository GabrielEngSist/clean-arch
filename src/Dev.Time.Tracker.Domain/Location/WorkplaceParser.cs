namespace Dev.Time.Tracker.Domain.Location;

public sealed record LocationParseResult(Workplace? Workplace, IReadOnlyList<string> Warnings);

public static class WorkplaceParser
{
    public static LocationParseResult Parse(string? freeText, string? city, string? state, string? country)
    {
        var warnings = new List<string>();
        var resolvedCity = city?.Trim();
        var resolvedState = state?.Trim();
        var resolvedCountry = country?.Trim();

        if (!string.IsNullOrWhiteSpace(freeText))
        {
            var parts = freeText
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length >= 1 && string.IsNullOrWhiteSpace(resolvedCity))
            {
                resolvedCity = parts[0];
            }

            if (parts.Length >= 2 && string.IsNullOrWhiteSpace(resolvedState))
            {
                resolvedState = parts[1];
            }

            if (parts.Length >= 3 && string.IsNullOrWhiteSpace(resolvedCountry))
            {
                resolvedCountry = string.Join(", ", parts.Skip(2));
            }
            else if (parts.Length == 2 && string.IsNullOrWhiteSpace(resolvedCountry))
            {
                warnings.Add("O local foi informado com dois campos. Interpretei como cidade e estado/UF; o país não foi informado.");
            }
        }

        if (string.IsNullOrWhiteSpace(resolvedCity) &&
            string.IsNullOrWhiteSpace(resolvedState) &&
            string.IsNullOrWhiteSpace(resolvedCountry))
        {
            return new LocationParseResult(null, warnings);
        }

        var countryCode = GeographicCatalog.CountryCode(resolvedCountry);
        if (!string.IsNullOrWhiteSpace(resolvedCountry) && countryCode is null)
        {
            warnings.Add($"Não foi possível mapear o país '{resolvedCountry}' para um código ISO. Feriados nacionais externos podem ficar incompletos.");
        }

        string? stateCode = null;
        if (countryCode is "BR" || (countryCode is null && GeographicCatalog.GetBrazilianStateCode(resolvedState) is not null))
        {
            stateCode = GeographicCatalog.GetBrazilianStateCode(resolvedState);
            if (resolvedState is not null && stateCode is null)
            {
                warnings.Add($"Não foi possível mapear o estado '{resolvedState}' para uma UF brasileira. Feriados estaduais não serão aplicados automaticamente.");
            }

            countryCode ??= "BR";
            resolvedCountry ??= "Brasil";
        }

        var workplace = new Workplace(resolvedCity, resolvedState, resolvedCountry, countryCode, stateCode);
        return new LocationParseResult(workplace, warnings);
    }
}
