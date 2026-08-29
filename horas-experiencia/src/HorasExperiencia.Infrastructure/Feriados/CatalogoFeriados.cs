using System.Net.Http.Json;
using System.Text.Json.Serialization;
using HorasExperiencia.Application.Common.Interfaces;
using HorasExperiencia.Domain.Calendario;
using HorasExperiencia.Domain.Localizacao;
using HorasExperiencia.Domain.Texto;

namespace HorasExperiencia.Infrastructure.Feriados;

public sealed class CatalogoFeriados : ICatalogoFeriados
{
    private readonly IHttpClientFactory _httpClientFactory;

    public CatalogoFeriados(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<ConsultaFeriados> ConsultarAsync(
        LocalTrabalho? local,
        DateOnly inicio,
        DateOnly fim,
        bool incluirPontosFacultativos,
        IReadOnlyList<Feriado> extras,
        CancellationToken cancellationToken)
    {
        var feriados = extras.ToList();
        var avisos = new List<string>();
        var nacionais = extras.Any(f => f.Abrangencia is AbrangenciaFeriado.Nacional);
        var estaduais = extras.Any(f => f.Abrangencia is AbrangenciaFeriado.Estadual);
        var municipais = extras.Any(f => f.Abrangencia is AbrangenciaFeriado.Municipal);

        if (local?.CodigoPais is "BR")
        {
            for (var ano = inicio.Year; ano <= fim.Year; ano++)
            {
                feriados.AddRange(CalendarioBrasil.Obter(ano, local.Uf, local.Cidade, incluirPontosFacultativos));
            }

            nacionais = true;
            estaduais = !string.IsNullOrWhiteSpace(local.Uf);
            municipais = CalendarioBrasil.CidadeNoCatalogo(local.Cidade, local.Uf);

            if (!string.IsNullOrWhiteSpace(local.Cidade) && !municipais)
            {
                avisos.Add(
                    $"A cidade '{local.Cidade}' não está no catálogo municipal interno. " +
                    "Nenhum feriado municipal foi inventado. Informe as datas locais se quiser descontá-las.");
            }

            if (string.IsNullOrWhiteSpace(local.Uf))
            {
                avisos.Add("A UF brasileira não foi identificada; feriados estaduais não foram aplicados.");
            }
        }
        else if (local?.CodigoPais is { Length: 2 } codigo)
        {
            var obtidos = await ObterNagerAsync(codigo, local, inicio.Year, fim.Year, avisos, cancellationToken);
            feriados.AddRange(obtidos.Feriados);
            nacionais = obtidos.Nacionais;
            estaduais = obtidos.Estaduais;
            municipais = false;

            if (!string.IsNullOrWhiteSpace(local.Cidade))
            {
                avisos.Add(
                    $"Feriados municipais de '{local.Cidade}' não são fornecidos automaticamente para {codigo}. " +
                    "Informe-os manualmente; nenhuma data municipal foi inventada.");
            }
        }
        else if (local is not null)
        {
            avisos.Add("O país do local não pôde ser resolvido para um calendário real. Feriados automáticos não foram aplicados.");
        }

        var noPeriodo = feriados
            .Where(f => f.Data >= inicio && f.Data <= fim)
            .GroupBy(f => (f.Data, f.Nome, f.Abrangencia, f.Uf, f.Cidade))
            .Select(g => g.First())
            .OrderBy(f => f.Data)
            .ToList();

        return new ConsultaFeriados(noPeriodo, avisos, nacionais, estaduais, municipais);
    }

    private async Task<(List<Feriado> Feriados, bool Nacionais, bool Estaduais)> ObterNagerAsync(
        string codigoPais,
        LocalTrabalho local,
        int anoInicio,
        int anoFim,
        List<string> avisos,
        CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient("NagerDate");
        var feriados = new List<Feriado>();
        var nacionais = false;
        var estaduais = false;

        for (var ano = anoInicio; ano <= anoFim; ano++)
        {
            try
            {
                var lista = await client.GetFromJsonAsync<List<NagerHoliday>>(
                    $"PublicHolidays/{ano}/{codigoPais}",
                    cancellationToken);

                if (lista is null)
                {
                    avisos.Add($"A API de feriados não retornou dados para {codigoPais} em {ano}.");
                    continue;
                }

                foreach (var item in lista)
                {
                    if (!DateOnly.TryParse(item.Date, out var data))
                    {
                        continue;
                    }

                    var global = item.Global;
                    var counties = item.Counties ?? [];
                    if (global)
                    {
                        feriados.Add(new Feriado(data, item.LocalName ?? item.Name ?? "Feriado nacional", AbrangenciaFeriado.Nacional));
                        nacionais = true;
                        continue;
                    }

                    if (counties.Count == 0)
                    {
                        feriados.Add(new Feriado(data, item.LocalName ?? item.Name ?? "Feriado", AbrangenciaFeriado.Nacional));
                        nacionais = true;
                        continue;
                    }

                    if (PertenceAoEstado(counties, local))
                    {
                        feriados.Add(new Feriado(
                            data,
                            item.LocalName ?? item.Name ?? "Feriado estadual",
                            AbrangenciaFeriado.Estadual,
                            local.Uf ?? local.Estado));
                        estaduais = true;
                    }
                }
            }
            catch (Exception ex)
            {
                avisos.Add($"Falha ao consultar o calendário público de {codigoPais} em {ano}: {ex.Message}");
            }
        }

        if (!nacionais)
        {
            avisos.Add($"Não foi possível montar o calendário nacional de {codigoPais} com datas reais neste ambiente.");
        }

        if (!string.IsNullOrWhiteSpace(local.Estado) && !estaduais)
        {
            avisos.Add(
                $"A fonte pública utilizada não devolveu feriados estaduais aplicáveis a '{local.Estado}'. " +
                "Eles não foram inventados.");
        }

        return (feriados, nacionais, estaduais);
    }

    private static bool PertenceAoEstado(IReadOnlyList<string> counties, LocalTrabalho local)
    {
        var candidatos = new[] { local.Uf, local.Estado }
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => Normalizador.SemAcentos(x!))
            .ToArray();

        foreach (var county in counties)
        {
            var normalizado = Normalizador.SemAcentos(county);
            if (candidatos.Any(c => normalizado.Contains(c, StringComparison.Ordinal)))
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
