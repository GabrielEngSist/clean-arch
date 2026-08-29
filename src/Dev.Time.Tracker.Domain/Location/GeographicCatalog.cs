using Dev.Time.Tracker.Domain.Text;

namespace Dev.Time.Tracker.Domain.Location;

public static class GeographicCatalog
{
    public static readonly IReadOnlyDictionary<string, string> CountriesByName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["brasil"] = "BR",
        ["brazil"] = "BR",
        ["br"] = "BR",
        ["portugal"] = "PT",
        ["pt"] = "PT",
        ["estados unidos"] = "US",
        ["estados unidos da america"] = "US",
        ["united states"] = "US",
        ["usa"] = "US",
        ["us"] = "US",
        ["espanha"] = "ES",
        ["spain"] = "ES",
        ["es"] = "ES",
        ["argentina"] = "AR",
        ["ar"] = "AR",
        ["uruguai"] = "UY",
        ["uruguay"] = "UY",
        ["uy"] = "UY",
        ["paraguai"] = "PY",
        ["paraguay"] = "PY",
        ["py"] = "PY",
        ["chile"] = "CL",
        ["cl"] = "CL",
        ["colombia"] = "CO",
        ["co"] = "CO",
        ["mexico"] = "MX",
        ["méxico"] = "MX",
        ["mx"] = "MX",
        ["canada"] = "CA",
        ["canadá"] = "CA",
        ["ca"] = "CA",
        ["franca"] = "FR",
        ["frança"] = "FR",
        ["france"] = "FR",
        ["fr"] = "FR",
        ["alemanha"] = "DE",
        ["germany"] = "DE",
        ["de"] = "DE",
        ["italia"] = "IT",
        ["itália"] = "IT",
        ["italy"] = "IT",
        ["it"] = "IT",
        ["reino unido"] = "GB",
        ["united kingdom"] = "GB",
        ["uk"] = "GB",
        ["gb"] = "GB",
        ["irlanda"] = "IE",
        ["ireland"] = "IE",
        ["ie"] = "IE",
        ["australia"] = "AU",
        ["austrália"] = "AU",
        ["au"] = "AU",
        ["japao"] = "JP",
        ["japão"] = "JP",
        ["japan"] = "JP",
        ["jp"] = "JP",
        ["holanda"] = "NL",
        ["paises baixos"] = "NL",
        ["países baixos"] = "NL",
        ["netherlands"] = "NL",
        ["nl"] = "NL",
        ["belgica"] = "BE",
        ["bélgica"] = "BE",
        ["belgium"] = "BE",
        ["be"] = "BE",
        ["suica"] = "CH",
        ["suíça"] = "CH",
        ["switzerland"] = "CH",
        ["ch"] = "CH",
        ["austria"] = "AT",
        ["áustria"] = "AT",
        ["at"] = "AT",
        ["suecia"] = "SE",
        ["suécia"] = "SE",
        ["sweden"] = "SE",
        ["se"] = "SE",
        ["noruega"] = "NO",
        ["norway"] = "NO",
        ["no"] = "NO",
        ["dinamarca"] = "DK",
        ["denmark"] = "DK",
        ["dk"] = "DK",
        ["polonia"] = "PL",
        ["polônia"] = "PL",
        ["poland"] = "PL",
        ["pl"] = "PL",
        ["india"] = "IN",
        ["índia"] = "IN",
        ["in"] = "IN",
        ["china"] = "CN",
        ["cn"] = "CN",
        ["africa do sul"] = "ZA",
        ["áfrica do sul"] = "ZA",
        ["south africa"] = "ZA",
        ["za"] = "ZA",
        ["nova zelandia"] = "NZ",
        ["nova zelândia"] = "NZ",
        ["new zealand"] = "NZ",
        ["nz"] = "NZ"
    };

    public static readonly IReadOnlyDictionary<string, string> BrazilianStatesByName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["ac"] = "AC",
        ["acre"] = "AC",
        ["al"] = "AL",
        ["alagoas"] = "AL",
        ["ap"] = "AP",
        ["amapa"] = "AP",
        ["amapá"] = "AP",
        ["am"] = "AM",
        ["amazonas"] = "AM",
        ["ba"] = "BA",
        ["bahia"] = "BA",
        ["ce"] = "CE",
        ["ceara"] = "CE",
        ["ceará"] = "CE",
        ["df"] = "DF",
        ["distrito federal"] = "DF",
        ["brasilia"] = "DF",
        ["brasília"] = "DF",
        ["es"] = "ES",
        ["espirito santo"] = "ES",
        ["espírito santo"] = "ES",
        ["go"] = "GO",
        ["goias"] = "GO",
        ["goiás"] = "GO",
        ["ma"] = "MA",
        ["maranhao"] = "MA",
        ["maranhão"] = "MA",
        ["mt"] = "MT",
        ["mato grosso"] = "MT",
        ["ms"] = "MS",
        ["mato grosso do sul"] = "MS",
        ["mg"] = "MG",
        ["minas gerais"] = "MG",
        ["pa"] = "PA",
        ["para"] = "PA",
        ["pará"] = "PA",
        ["pb"] = "PB",
        ["paraiba"] = "PB",
        ["paraíba"] = "PB",
        ["pr"] = "PR",
        ["parana"] = "PR",
        ["paraná"] = "PR",
        ["pe"] = "PE",
        ["pernambuco"] = "PE",
        ["pi"] = "PI",
        ["piaui"] = "PI",
        ["piauí"] = "PI",
        ["rj"] = "RJ",
        ["rio de janeiro"] = "RJ",
        ["rn"] = "RN",
        ["rio grande do norte"] = "RN",
        ["rs"] = "RS",
        ["rio grande do sul"] = "RS",
        ["ro"] = "RO",
        ["rondonia"] = "RO",
        ["rondônia"] = "RO",
        ["rr"] = "RR",
        ["roraima"] = "RR",
        ["sc"] = "SC",
        ["santa catarina"] = "SC",
        ["sp"] = "SP",
        ["sao paulo"] = "SP",
        ["são paulo"] = "SP",
        ["se"] = "SE",
        ["sergipe"] = "SE",
        ["to"] = "TO",
        ["tocantins"] = "TO"
    };

    public static string? CountryCode(string? country)
    {
        if (string.IsNullOrWhiteSpace(country))
        {
            return null;
        }

        var key = Normalizer.RemoveAccents(country);
        return CountriesByName.TryGetValue(key, out var code)
            ? code
            : country.Trim().Length == 2
                ? country.Trim().ToUpperInvariant()
                : null;
    }

    public static string? GetBrazilianStateCode(string? state)
    {
        if (string.IsNullOrWhiteSpace(state))
        {
            return null;
        }

        var key = Normalizer.RemoveAccents(state);
        return BrazilianStatesByName.TryGetValue(key, out var stateCode) ? stateCode : null;
    }
}
