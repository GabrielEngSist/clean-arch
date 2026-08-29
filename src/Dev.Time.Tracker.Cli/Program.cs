using System.Text.Json;
using Dev.Time.Tracker.Application;
using Dev.Time.Tracker.Application.CalcularHoras;
using Dev.Time.Tracker.Contracts;
using Dev.Time.Tracker.Infrastructure;
using Dev.Time.Tracker.Domain.Ranking;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var jsonOpts = new JsonSerializerOptions
{
    PropertyNameCaseInsensitive = true,
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    WriteIndented = false
};

if (args.Any(a => a is "-h" or "--help"))
{
    ImprimirAjuda();
    return 0;
}

Dictionary<string, string> mapaArgs;
try
{
    mapaArgs = ParseArgs(args);
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    ImprimirAjuda();
    return 1;
}

if (mapaArgs.TryGetValue("horas-jogadas", out var horasJogadasTexto) && !mapaArgs.ContainsKey("inicio"))
{
    try
    {
        var horas = double.Parse(horasJogadasTexto, System.Globalization.CultureInfo.InvariantCulture);
        var xp = mapaArgs.TryGetValue("xp-por-hora", out var xpTexto)
            ? double.Parse(xpTexto, System.Globalization.CultureInfo.InvariantCulture)
            : CalculadoraRanking.XpPorHoraPadrao;
        var n = mapaArgs.TryGetValue("ranking-n", out var nTexto)
            ? double.Parse(nTexto, System.Globalization.CultureInfo.InvariantCulture)
            : CalculadoraRanking.NPadrao;
        var p = mapaArgs.TryGetValue("ranking-p", out var pTexto)
            ? double.Parse(pTexto, System.Globalization.CultureInfo.InvariantCulture)
            : CalculadoraRanking.PPadrao;

        var ranking = CalculadoraRanking.Calcular(horas, xp, n, p, "horas jogadas");
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.WriteLine(ranking.Relatorio);
        return 0;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine(ex.Message);
        return 1;
    }
}

CalcularHorasRequest request;
try
{
    request = await CarregarRequestAsync(args, jsonOpts, mapaArgs);
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    ImprimirAjuda();
    return 1;
}

var builder = Host.CreateApplicationBuilder();
builder.Services.AddApplication();
builder.Services.AddInfrastructure();
using var host = builder.Build();

var handler = host.Services.GetRequiredService<ISender>();

try
{
    var query = Mapear(request);
    var resultado = await handler.Send(query);
    Console.OutputEncoding = System.Text.Encoding.UTF8;
    Console.WriteLine(resultado.Relatorio);
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

static async Task<CalcularHorasRequest> CarregarRequestAsync(
    string[] args,
    JsonSerializerOptions jsonOpts,
    Dictionary<string, string> mapa)
{
    CalcularHorasRequest request;

    if (mapa.TryGetValue("json", out var caminhoJson))
    {
        var json = await File.ReadAllTextAsync(caminhoJson);
        request = JsonSerializer.Deserialize<CalcularHorasRequest>(json, jsonOpts)
                  ?? throw new InvalidOperationException("Não foi possível ler o JSON informado.");
    }
    else
    {
        request = new CalcularHorasRequest();
    }

    if (mapa.TryGetValue("inicio", out var inicio))
    {
        request.DataInicial = DateOnly.Parse(inicio);
    }

    if (mapa.TryGetValue("fim", out var fim))
    {
        request.DataFinal = DateOnly.Parse(fim);
    }

    if (mapa.TryGetValue("local", out var local))
    {
        request.Local = local;
    }

    if (mapa.TryGetValue("horas-diarias", out var horas))
    {
        request.HorasDiarias = decimal.Parse(horas, System.Globalization.CultureInfo.InvariantCulture);
    }

    if (mapa.TryGetValue("dias", out var dias))
    {
        request.DiasDaSemana = dias;
    }

    if (mapa.TryGetValue("produtivo", out var produtivo))
    {
        request.PercentualProdutivo = decimal.Parse(produtivo, System.Globalization.CultureInfo.InvariantCulture);
    }

    if (mapa.TryGetValue("atividade-principal", out var principal))
    {
        request.PercentualAtividadePrincipal = decimal.Parse(principal, System.Globalization.CultureInfo.InvariantCulture);
    }

    if (mapa.TryGetValue("extras", out var extras))
    {
        request.HorasExtras = decimal.Parse(extras, System.Globalization.CultureInfo.InvariantCulture);
    }

    if (mapa.TryGetValue("extras-periodo", out var periodo))
    {
        request.PeriodicidadeHorasExtras = periodo;
    }

    if (mapa.TryGetValue("ferias", out var ferias))
    {
        request.DiasDeFeriasPorAno = decimal.Parse(ferias, System.Globalization.CultureInfo.InvariantCulture);
    }

    if (mapa.TryGetValue("ranking-n", out var rankingN))
    {
        request.RankingN = decimal.Parse(rankingN, System.Globalization.CultureInfo.InvariantCulture);
    }

    if (mapa.TryGetValue("ranking-p", out var rankingP))
    {
        request.RankingP = decimal.Parse(rankingP, System.Globalization.CultureInfo.InvariantCulture);
    }

    if (mapa.TryGetValue("xp-por-hora", out var xpPorHora))
    {
        request.XpPorHora = decimal.Parse(xpPorHora, System.Globalization.CultureInfo.InvariantCulture);
    }

    if (mapa.ContainsKey("sem-facultativos"))
    {
        request.IncluirPontosFacultativos = false;
    }

    if (mapa.TryGetValue("afastamentos", out var afastamentos))
    {
        request.Afastamentos = afastamentos
            .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(ParsePeriodo)
            .ToList();
    }

    if (mapa.TryGetValue("periodos-ferias", out var periodosFerias))
    {
        request.PeriodosDeFerias = periodosFerias
            .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(ParsePeriodo)
            .ToList();
    }

    return request;
}

static PeriodoRequest ParsePeriodo(string texto)
{
    var partes = texto.Split(':', StringSplitOptions.TrimEntries);
    if (partes.Length < 2)
    {
        throw new ArgumentException($"Período inválido: '{texto}'. Use AAAA-MM-DD:AAAA-MM-DD:motivo.");
    }

    return new PeriodoRequest
    {
        Inicio = DateOnly.Parse(partes[0]),
        Fim = DateOnly.Parse(partes[1]),
        Motivo = partes.Length > 2 ? partes[2] : null
    };
}

static Dictionary<string, string> ParseArgs(string[] args)
{
    var mapa = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    for (var i = 0; i < args.Length; i++)
    {
        var atual = args[i];
        if (!atual.StartsWith("--", StringComparison.Ordinal))
        {
            continue;
        }

        var nome = atual[2..];
        if (nome is "sem-facultativos" or "help")
        {
            mapa[nome] = "true";
            continue;
        }

        if (i + 1 >= args.Length)
        {
            throw new ArgumentException($"A opção --{nome} exige um valor.");
        }

        mapa[nome] = args[++i];
    }

    return mapa;
}

static CalcularHorasQuery Mapear(CalcularHorasRequest request) => new()
{
    DataInicial = request.DataInicial,
    DataFinal = request.DataFinal,
    Local = request.Local,
    Cidade = request.Cidade,
    Estado = request.Estado,
    Pais = request.Pais,
    HorasDiarias = request.HorasDiarias,
    DiasDaSemana = request.DiasDaSemana,
    DiasDaSemanaLista = request.DiasDaSemanaLista,
    PercentualProdutivo = request.PercentualProdutivo,
    PercentualAtividadePrincipal = request.PercentualAtividadePrincipal,
    HorasExtras = request.HorasExtras,
    PeriodicidadeHorasExtras = request.PeriodicidadeHorasExtras,
    DiasDeFeriasPorAno = request.DiasDeFeriasPorAno,
    PeriodosDeFerias = request.PeriodosDeFerias?
        .Select(p => new PeriodoEntrada { Inicio = p.Inicio, Fim = p.Fim, Motivo = p.Motivo })
        .ToList(),
    Afastamentos = request.Afastamentos?
        .Select(p => new PeriodoEntrada { Inicio = p.Inicio, Fim = p.Fim, Motivo = p.Motivo })
        .ToList(),
        IncluirPontosFacultativos = request.IncluirPontosFacultativos,
        FeriadosAdicionais = request.FeriadosAdicionais?
            .Select(f => new FeriadoEntrada { Data = f.Data, Nome = f.Nome })
            .ToList(),
        RankingN = request.RankingN,
        RankingP = request.RankingP,
        XpPorHora = request.XpPorHora
    };

static void ImprimirAjuda()
{
    Console.WriteLine("""
        Dev.Time.Tracker — cálculo de horas de experiência profissional (.NET 10)

        Uso:
          dotnet run --project src/Dev.Time.Tracker.Cli -- [opções]

        Opções:
          --inicio AAAA-MM-DD
          --fim AAAA-MM-DD
          --local "Cidade, Estado, País"
          --horas-diarias 8
          --dias "seg,ter,qua,qui,sex"
          --produtivo 70
          --atividade-principal 80
          --extras 2
          --extras-periodo dia|semana|mes
          --ferias 30
          --periodos-ferias "2023-01-02:2023-01-31:férias"
          --afastamentos "2022-03-01:2022-03-15:licença"
          --sem-facultativos
          --ranking-n 10
          --ranking-p 2
          --xp-por-hora 100
          --horas-jogadas 2500
          --json arquivo.json

        Só ranking (sem calendário):
          --horas-jogadas 2500 --xp-por-hora 100 --ranking-n 10 --ranking-p 2

        Variáveis omitidas não são inventadas: entram no relatório como pendências,
        com a fórmula parametrizada correspondente.
        """);
}
