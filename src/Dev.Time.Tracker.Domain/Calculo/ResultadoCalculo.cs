using Dev.Time.Tracker.Domain.Calendario;

namespace Dev.Time.Tracker.Domain.Calculo;

public sealed record EtapaCalculo(
    int Numero,
    string Titulo,
    string Descricao,
    decimal? Valor,
    string? Unidade,
    IReadOnlyList<string> Detalhes);

public sealed record ResumoAnual(
    int Ano,
    int DiasCorridos,
    int DiasUteisPossiveis,
    int FeriadosEmDiasUteis,
    int DiasDeFerias,
    int DiasDeAfastamento,
    int DiasTrabalhados,
    decimal? HorasNormais);

public sealed record FeriadoDescontado(
    DateOnly Data,
    string Nome,
    AbrangenciaFeriado Abrangencia,
    bool CaiuEmDiaUtil,
    bool Facultativo);

public sealed record TotaisCalculo(
    int TotalDiasCorridos,
    int TotalDiasUteisPossiveis,
    int TotalDiasEfetivamenteTrabalhados,
    decimal? TotalHorasNormais,
    decimal? TotalHorasExtras,
    decimal? TotalHorasBrutas,
    decimal? TotalHorasProdutivas,
    decimal? TotalHorasAtividadePrincipal);

public sealed record ResultadoCalculo
{
    public required ParametrosCalculo Parametros { get; init; }
    public required TotaisCalculo Totais { get; init; }
    public required IReadOnlyList<EtapaCalculo> Etapas { get; init; }
    public required IReadOnlyList<ResumoAnual> PorAno { get; init; }
    public required IReadOnlyList<FeriadoDescontado> Feriados { get; init; }
    public required IReadOnlyList<VariavelAusente> VariaveisAusentes { get; init; }
    public required IReadOnlyList<string> Avisos { get; init; }
    public required string Relatorio { get; init; }
    public decimal FeriasCalendarioProporcionais { get; init; }
    public decimal FeriasDiasUteisEstimados { get; init; }
    public bool FeriasPorEstimativa { get; init; }
    public decimal FracaoDeMeses { get; init; }
    public decimal FracaoDeSemanasTrabalhadas { get; init; }
    public Ranking.ResultadoRanking? Ranking { get; init; }
}
