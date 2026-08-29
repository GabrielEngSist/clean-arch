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
        string N4(double v) => v.ToString("N4", c);
        string N2(double v) => v.ToString("N2", c);

        var texto = new StringBuilder();
        texto.AppendLine("TÍTULO / RANKING (com base nas horas)");
        texto.AppendLine(new string('=', 64));
        texto.AppendLine();
        texto.AppendLine("Passo a passo");
        texto.AppendLine($"1. Horas para Imortal: Hmax = N × 10³ = {N4(r.N)} × 1.000 = {N4(r.Hmax)} h");
        texto.AppendLine($"2. XP para Imortal: Hmax × XP/h = {N4(r.Hmax)} × {N4(r.XpPorHora)} = {N4(r.XpImortal)}");
        texto.AppendLine($"3. XP total: horas × XP/h = {N4(r.Horas)} × {N4(r.XpPorHora)} = {N4(r.XpTotal)}");
        texto.AppendLine($"4. Ranking atual: i = floor(13 × (XP_total / XP_Imortal)^(1/p)) = {r.Indice} → {r.Titulo}");
        texto.AppendLine($"5. XP mínimo do ranking atual: {N4(r.XpAtualDoRanking)}");
        texto.AppendLine($"6. XP do próximo ranking: {(r.XpProximoRanking is null ? "nenhum (Imortal)" : N4(r.XpProximoRanking.Value))}");
        texto.AppendLine($"7. XP que falta: {N4(r.XpRestante)}");
        texto.AppendLine($"8. Horas que faltam: {N4(r.HorasRestantes)}");
        texto.AppendLine($"9. Progresso no ranking: {N2(r.ProgressoNoRanking)}%");
        texto.AppendLine($"10. Progresso até Imortal: {N2(r.ProgressoAteImortal)}%");
        texto.AppendLine();
        texto.AppendLine("Resultado");
        texto.AppendLine($"Horas jogadas: {N4(r.Horas)} ({r.HorasUtilizadasDe})");
        texto.AppendLine($"XP por hora: {N4(r.XpPorHora)}");
        texto.AppendLine($"XP total: {N4(r.XpTotal)}");
        texto.AppendLine($"N: {N4(r.N)}   p: {N4(r.P)}");
        texto.AppendLine($"Ranking atual: {r.Titulo} (índice {r.Indice})");
        texto.AppendLine($"Progresso no ranking: {N2(r.ProgressoNoRanking)}%");
        texto.AppendLine($"XP atual do ranking: {N4(r.XpAtualDoRanking)}");
        texto.AppendLine($"XP necessário para o próximo ranking: {(r.XpProximoRanking is null ? "0" : N4(r.XpProximoRanking.Value))}");
        texto.AppendLine($"XP restante: {N4(r.XpRestante)}");
        texto.AppendLine($"Horas restantes: {N4(r.HorasRestantes)}");
        texto.AppendLine($"Próximo ranking: {r.ProximoTitulo ?? "Nenhum"}");
        texto.AppendLine($"Progresso total até Imortal: {N2(r.ProgressoAteImortal)}%");
        if (r.EImortal)
        {
            texto.AppendLine($"XP excedente: {N4(r.XpExcedente)}");
        }

        texto.AppendLine();
        texto.AppendLine("Tabela de limites  (T(i) = Hmax × (i/13)^p ; XP_limite = T(i) × XP/h)");
        texto.AppendLine("Ranking            Índice  Horas mínimas      XP mínimo");
        foreach (var linha in r.Tabela)
        {
            texto.AppendLine(
                $"{linha.Titulo,-18} {linha.Indice,6}  {N4(linha.HorasMinimas),16}  {N4(linha.XpMinimo),16}");
        }

        return texto.ToString();
    }
}
