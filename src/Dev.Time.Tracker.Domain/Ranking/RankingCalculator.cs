using System.Globalization;
using System.Text;

namespace Dev.Time.Tracker.Domain.Ranking;

/// <summary>
/// Ranking potencial T(i) = Hmax × (i / 13)^p, com Hmax = N × 10³.
/// Os cálculos intermediários usam double sem arredondar; o arredondamento
/// fica só na apresentação do relatório.
/// </summary>
public static class RankingCalculator
{
    public const double DefaultN = 10;
    public const double DefaultP = 2;
    public const double DefaultXpPerHour = 100;

    public static RankingResult Calculate(
        double hours,
        double xpPerHour,
        double n,
        double p,
        string hoursUsedFrom)
    {
        if (hours < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(hours), "As horas não podem ser negativas.");
        }

        if (xpPerHour <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(xpPerHour), "XP por hora deve ser maior que zero.");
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
        var immortalXp = hmax * xpPerHour;
        var totalXp = hours * xpPerHour;

        var table = new RankingThreshold[RankingTitles.Count];
        for (var i = 0; i < RankingTitles.Count; i++)
        {
            var minimumHours = MinimumHoursThreshold(i, hmax, p);
            table[i] = new RankingThreshold(i, RankingTitles.Names[i], minimumHours, minimumHours * xpPerHour);
        }

        var index = totalXp >= immortalXp
            ? RankingTitles.MaxIndex
            : (int)Math.Floor(RankingTitles.MaxIndex * Math.Pow(totalXp / immortalXp, 1d / p));

        index = Math.Clamp(index, 0, RankingTitles.MaxIndex);

        var isImmortal = index >= RankingTitles.MaxIndex || totalXp >= immortalXp;
        var currentXp = table[index].MinimumXp;
        double rankingProgress;
        double remainingXp;
        double remainingHours;
        double? nextXp;
        string? nextTitle;
        double excessXp;

        if (isImmortal)
        {
            rankingProgress = 100;
            remainingXp = 0;
            remainingHours = 0;
            nextXp = null;
            nextTitle = null;
            excessXp = Math.Max(0, totalXp - immortalXp);
            index = RankingTitles.MaxIndex;
            currentXp = table[index].MinimumXp;
        }
        else
        {
            var followingXp = table[index + 1].MinimumXp;
            var range = followingXp - currentXp;
            rankingProgress = range <= 0 ? 100 : ((totalXp - currentXp) / range) * 100d;
            rankingProgress = Math.Clamp(rankingProgress, 0, 100);
            nextXp = followingXp;
            nextTitle = table[index + 1].Title;
            remainingXp = Math.Max(0, followingXp - totalXp);
            remainingHours = remainingXp / xpPerHour;
            excessXp = 0;
        }

        var immortalProgress = Math.Clamp((totalXp / immortalXp) * 100d, 0, 100);

        var result = new RankingResult
        {
            Hours = hours,
            XpPerHour = xpPerHour,
            N = n,
            P = p,
            Hmax = hmax,
            TotalXp = totalXp,
            ImmortalXp = immortalXp,
            Index = index,
            Title = RankingTitles.Names[index],
            ProgressInRanking = rankingProgress,
            ProgressToImmortal = immortalProgress,
            CurrentRankingXp = currentXp,
            NextRankingXp = nextXp,
            RemainingXp = remainingXp,
            RemainingHours = remainingHours,
            NextTitle = nextTitle,
            ExcessXp = excessXp,
            IsImmortal = isImmortal,
            HoursUsedFrom = hoursUsedFrom,
            Table = table,
            Report = string.Empty
        };

        return result with { Report = GenerateReport(result) };
    }

    public static double MinimumHoursThreshold(int index, double hmax, double p)
    {
        if (index <= 0)
        {
            return 0;
        }

        if (index >= RankingTitles.MaxIndex)
        {
            return hmax;
        }

        return hmax * Math.Pow(index / (double)RankingTitles.MaxIndex, p);
    }

    public static IReadOnlyDictionary<double, IReadOnlyList<RankingThreshold>> CompareCurves(double n, IReadOnlyList<double> pValues)
    {
        var hmax = n * 1_000d;
        var map = new Dictionary<double, IReadOnlyList<RankingThreshold>>();
        foreach (var p in pValues)
        {
            map[p] = Enumerable.Range(0, RankingTitles.Count)
                .Select(i => new RankingThreshold(i, RankingTitles.Names[i], MinimumHoursThreshold(i, hmax, p), 0))
                .ToList();
        }

        return map;
    }

    private static string GenerateReport(RankingResult r)
    {
        var c = CultureInfo.GetCultureInfo("pt-BR");
        string N4(double v) => v.ToString("N4", c);
        string N2(double v) => v.ToString("N2", c);

        var text = new StringBuilder();
        text.AppendLine("TÍTULO / RANKING (com base nas horas)");
        text.AppendLine(new string('=', 64));
        text.AppendLine();
        text.AppendLine("Passo a passo");
        text.AppendLine($"1. Horas para Imortal: Hmax = N × 10³ = {N4(r.N)} × 1.000 = {N4(r.Hmax)} h");
        text.AppendLine($"2. XP para Imortal: Hmax × XP/h = {N4(r.Hmax)} × {N4(r.XpPerHour)} = {N4(r.ImmortalXp)}");
        text.AppendLine($"3. XP total: horas × XP/h = {N4(r.Hours)} × {N4(r.XpPerHour)} = {N4(r.TotalXp)}");
        text.AppendLine($"4. Ranking atual: i = floor(13 × (XP_total / XP_Imortal)^(1/p)) = {r.Index} → {r.Title}");
        text.AppendLine($"5. XP mínimo do ranking atual: {N4(r.CurrentRankingXp)}");
        text.AppendLine($"6. XP do próximo ranking: {(r.NextRankingXp is null ? "nenhum (Imortal)" : N4(r.NextRankingXp.Value))}");
        text.AppendLine($"7. XP que falta: {N4(r.RemainingXp)}");
        text.AppendLine($"8. Horas que faltam: {N4(r.RemainingHours)}");
        text.AppendLine($"9. Progresso no ranking: {N2(r.ProgressInRanking)}%");
        text.AppendLine($"10. Progresso até Imortal: {N2(r.ProgressToImmortal)}%");
        text.AppendLine();
        text.AppendLine("Resultado");
        text.AppendLine($"Horas jogadas: {N4(r.Hours)} ({r.HoursUsedFrom})");
        text.AppendLine($"XP por hora: {N4(r.XpPerHour)}");
        text.AppendLine($"XP total: {N4(r.TotalXp)}");
        text.AppendLine($"N: {N4(r.N)}   p: {N4(r.P)}");
        text.AppendLine($"Ranking atual: {r.Title} (índice {r.Index})");
        text.AppendLine($"Progresso no ranking: {N2(r.ProgressInRanking)}%");
        text.AppendLine($"XP atual do ranking: {N4(r.CurrentRankingXp)}");
        text.AppendLine($"XP necessário para o próximo ranking: {(r.NextRankingXp is null ? "0" : N4(r.NextRankingXp.Value))}");
        text.AppendLine($"XP restante: {N4(r.RemainingXp)}");
        text.AppendLine($"Horas restantes: {N4(r.RemainingHours)}");
        text.AppendLine($"Próximo ranking: {r.NextTitle ?? "Nenhum"}");
        text.AppendLine($"Progresso total até Imortal: {N2(r.ProgressToImmortal)}%");
        if (r.IsImmortal)
        {
            text.AppendLine($"XP excedente: {N4(r.ExcessXp)}");
        }

        text.AppendLine();
        text.AppendLine("Tabela de limites  (T(i) = Hmax × (i/13)^p ; XP_limite = T(i) × XP/h)");
        text.AppendLine("Ranking            Índice  Horas mínimas      XP mínimo");
        foreach (var row in r.Table)
        {
            text.AppendLine(
                $"{row.Title,-18} {row.Index,6}  {N4(row.MinimumHours),16}  {N4(row.MinimumXp),16}");
        }

        return text.ToString();
    }
}
