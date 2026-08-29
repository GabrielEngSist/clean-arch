namespace Dev.Time.Tracker.Domain.Ranking;

public static class TitulosRanking
{
    public static readonly string[] Nomes =
    [
        "Iniciante",
        "Novato",
        "Amador",
        "Hobby",
        "Entusiasta",
        "Dedicado",
        "Fanático",
        "Especialista",
        "Prodígio",
        "Campeão",
        "Cérebro",
        "Legend",
        "Grão Mestre",
        "Imortal"
    ];

    public const int Quantidade = 14;
    public const int IndiceMaximo = 13;
}

public sealed record LimiteRanking(
    int Indice,
    string Titulo,
    double HorasMinimas,
    double XpMinimo);

public sealed record ResultadoRanking
{
    public required double Horas { get; init; }
    public required double XpPorHora { get; init; }
    public required double N { get; init; }
    public required double P { get; init; }
    public required double Hmax { get; init; }
    public required double XpTotal { get; init; }
    public required double XpImortal { get; init; }
    public required int Indice { get; init; }
    public required string Titulo { get; init; }
    public required double ProgressoNoRanking { get; init; }
    public required double ProgressoAteImortal { get; init; }
    public required double XpAtualDoRanking { get; init; }
    public required double? XpProximoRanking { get; init; }
    public required double XpRestante { get; init; }
    public required double HorasRestantes { get; init; }
    public required string? ProximoTitulo { get; init; }
    public required double XpExcedente { get; init; }
    public required bool EImortal { get; init; }
    public required string HorasUtilizadasDe { get; init; }
    public required IReadOnlyList<LimiteRanking> Tabela { get; init; }
    public required string Relatorio { get; init; }
}
