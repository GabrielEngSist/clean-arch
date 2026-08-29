using System.Globalization;
using System.Text;

namespace Dev.Time.Tracker.Domain.Ranking;

/// <summary>
/// Ranking potencial T(i) = Hmax × (i / 13)^p, com Hmax = N × 10³.
/// Os cálculos intermediários usam double sem arredondar; o arredondamento
/// fica só na apresentação do relatório.
/// </summary>
public static class CalculadoraRanking
{
    public const double NPadrao = 10;
    public const double PPadrao = 2;
    public const double XpPorHoraPadrao = 100;

    public static ResultadoRanking Calcular(
        double horas,
        double xpPorHora,
        double n,
        double p,
        string horasUtilizadasDe)
    {
        if (horas < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(horas), "As horas não podem ser negativas.");
        }

        if (xpPorHora <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(xpPorHora), "XP por hora deve ser maior que zero.");
        }

        if (n <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(n), "N deve ser maior que zero.");
        }

        if (p <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(p), "p deve ser maior que zero.");
        }

        var hmax = n * 1_000d;
        var xpImortal = hmax * xpPorHora;
        var xpTotal = horas * xpPorHora;

        var tabela = new LimiteRanking[TitulosRanking.Quantidade];
        for (var i = 0; i < TitulosRanking.Quantidade; i++)
        {
            var horasMinimas = LimiteHoras(i, hmax, p);
            tabela[i] = new LimiteRanking(i, TitulosRanking.Nomes[i], horasMinimas, horasMinimas * xpPorHora);
        }

        var indice = xpTotal >= xpImortal
            ? TitulosRanking.IndiceMaximo
            : (int)Math.Floor(TitulosRanking.IndiceMaximo * Math.Pow(xpTotal / xpImortal, 1d / p));

        indice = Math.Clamp(indice, 0, TitulosRanking.IndiceMaximo);

        var eImortal = indice >= TitulosRanking.IndiceMaximo || xpTotal >= xpImortal;
        var xpAtual = tabela[indice].XpMinimo;
        double progressoRanking;
        double xpRestante;
        double horasRestantes;
        double? xpProximo;
        string? proximoTitulo;
        double xpExcedente;

        if (eImortal)
        {
            progressoRanking = 100;
            xpRestante = 0;
            horasRestantes = 0;
            xpProximo = null;
            proximoTitulo = null;
            xpExcedente = Math.Max(0, xpTotal - xpImortal);
            indice = TitulosRanking.IndiceMaximo;
            xpAtual = tabela[indice].XpMinimo;
        }
        else
        {
            var xpSeguinte = tabela[indice + 1].XpMinimo;
            var faixa = xpSeguinte - xpAtual;
            progressoRanking = faixa <= 0 ? 100 : ((xpTotal - xpAtual) / faixa) * 100d;
            progressoRanking = Math.Clamp(progressoRanking, 0, 100);
            xpProximo = xpSeguinte;
            proximoTitulo = tabela[indice + 1].Titulo;
            xpRestante = Math.Max(0, xpSeguinte - xpTotal);
            horasRestantes = xpRestante / xpPorHora;
            xpExcedente = 0;
        }

        var progressoImortal = Math.Clamp((xpTotal / xpImortal) * 100d, 0, 100);

        var resultado = new ResultadoRanking
        {
            Horas = horas,
            XpPorHora = xpPorHora,
            N = n,
            P = p,
            Hmax = hmax,
            XpTotal = xpTotal,
            XpImortal = xpImortal,
            Indice = indice,
            Titulo = TitulosRanking.Nomes[indice],
            ProgressoNoRanking = progressoRanking,
            ProgressoAteImortal = progressoImortal,
            XpAtualDoRanking = xpAtual,
            XpProximoRanking = xpProximo,
            XpRestante = xpRestante,
            HorasRestantes = horasRestantes,
            ProximoTitulo = proximoTitulo,
            XpExcedente = xpExcedente,
            EImortal = eImortal,
            HorasUtilizadasDe = horasUtilizadasDe,
            Tabela = tabela,
            Relatorio = string.Empty
        };

        return resultado with { Relatorio = GerarRelatorio(resultado) };
    }

    public static double LimiteHoras(int indice, double hmax, double p)
    {
        if (indice <= 0)
        {
            return 0;
        }

        if (indice >= TitulosRanking.IndiceMaximo)
        {
            return hmax;
        }

        return hmax * Math.Pow(indice / (double)TitulosRanking.IndiceMaximo, p);
    }

    public static IReadOnlyDictionary<double, IReadOnlyList<LimiteRanking>> CompararCurvas(double n, IReadOnlyList<double> valoresP)
    {
        var hmax = n * 1_000d;
        var mapa = new Dictionary<double, IReadOnlyList<LimiteRanking>>();
        foreach (var p in valoresP)
        {
            mapa[p] = Enumerable.Range(0, TitulosRanking.Quantidade)
                .Select(i => new LimiteRanking(i, TitulosRanking.Nomes[i], LimiteHoras(i, hmax, p), 0))
                .ToList();
        }

        return mapa;
    }

    private static string GerarRelatorio(ResultadoRanking r)
    {
        var c = CultureInfo.GetCultureInfo("pt-BR");
        var texto = new StringBuilder();
        texto.AppendLine("TÍTULO / RANKING (com base nas horas)");
        texto.AppendLine(new string('-', 64));
        texto.AppendLine($"Horas utilizadas ({r.HorasUtilizadasDe}): {r.Horas.ToString("N4", c)}");
        texto.AppendLine($"XP por hora: {r.XpPorHora.ToString("N4", c)}");
        texto.AppendLine($"N: {r.N.ToString("N4", c)}  →  Hmax = N × 10³ = {r.Hmax.ToString("N4", c)} h");
        texto.AppendLine($"p (curvatura): {r.P.ToString("N4", c)}");
        texto.AppendLine($"XP total = horas × XP/h = {r.XpTotal.ToString("N4", c)}");
        texto.AppendLine($"XP Imortal = Hmax × XP/h = {r.XpImortal.ToString("N4", c)}");
        texto.AppendLine();
        texto.AppendLine($"Ranking atual: {r.Titulo} (índice {r.Indice})");
        texto.AppendLine($"Progresso no ranking: {r.ProgressoNoRanking.ToString("N2", c)}%");
        texto.AppendLine($"XP atual do ranking: {r.XpAtualDoRanking.ToString("N4", c)}");
        texto.AppendLine($"XP necessário para o próximo ranking: {(r.XpProximoRanking is null ? "—" : r.XpProximoRanking.Value.ToString("N4", c))}");
        texto.AppendLine($"XP restante: {r.XpRestante.ToString("N4", c)}");
        texto.AppendLine($"Horas restantes: {r.HorasRestantes.ToString("N4", c)}");
        texto.AppendLine($"Próximo ranking: {r.ProximoTitulo ?? "Nenhum"}");
        texto.AppendLine($"Progresso total até Imortal: {r.ProgressoAteImortal.ToString("N2", c)}%");
        if (r.EImortal)
        {
            texto.AppendLine($"XP excedente: {r.XpExcedente.ToString("N4", c)}");
        }

        return texto.ToString();
    }
}
