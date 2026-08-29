using Dev.Time.Tracker.Domain.Calculo;
using MediatR;

namespace Dev.Time.Tracker.Application.CalcularHoras;

public sealed class PeriodoEntrada
{
    public DateOnly Inicio { get; init; }
    public DateOnly Fim { get; init; }
    public string? Motivo { get; init; }
}

public sealed class FeriadoEntrada
{
    public DateOnly Data { get; init; }
    public string Nome { get; init; } = "Feriado informado";
}

public sealed class CalcularHorasQuery : IRequest<ResultadoCalculo>
{
    public DateOnly? DataInicial { get; init; }
    public DateOnly? DataFinal { get; init; }
    public string? Local { get; init; }
    public string? Cidade { get; init; }
    public string? Estado { get; init; }
    public string? Pais { get; init; }
    public decimal? HorasDiarias { get; init; }
    public string? DiasDaSemana { get; init; }
    public IReadOnlyList<string>? DiasDaSemanaLista { get; init; }
    public decimal? PercentualProdutivo { get; init; }
    public decimal? PercentualAtividadePrincipal { get; init; }
    public decimal? HorasExtras { get; init; }
    public string? PeriodicidadeHorasExtras { get; init; }
    public decimal? DiasDeFeriasPorAno { get; init; }
    public IReadOnlyList<PeriodoEntrada>? PeriodosDeFerias { get; init; }
    public IReadOnlyList<PeriodoEntrada>? Afastamentos { get; init; }
    public bool IncluirPontosFacultativos { get; init; } = true;
    public IReadOnlyList<FeriadoEntrada>? FeriadosAdicionais { get; init; }
    public decimal? RankingN { get; init; }
    public decimal? RankingP { get; init; }
    public decimal? XpPorHora { get; init; }
}
