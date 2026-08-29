using Dev.Time.Tracker.Domain.Calendario;
using Dev.Time.Tracker.Domain.Jornada;
using Dev.Time.Tracker.Domain.Localizacao;

namespace Dev.Time.Tracker.Domain.Calculo;

public sealed class ParametrosCalculo
{
    public required DateOnly DataInicial { get; init; }
    public required DateOnly DataFinal { get; init; }
    public LocalTrabalho? Local { get; init; }
    public decimal? HorasDiarias { get; init; }
    public IReadOnlySet<DayOfWeek>? DiasTrabalho { get; init; }
    public decimal? PercentualProdutivo { get; init; }
    public decimal? PercentualAtividadePrincipal { get; init; }
    public decimal? HorasExtras { get; init; }
    public PeriodicidadeHorasExtras? PeriodicidadeExtras { get; init; }
    public decimal? DiasFeriasPorAno { get; init; }
    public IReadOnlyList<PeriodoAusencia> PeriodosFerias { get; init; } = [];
    public IReadOnlyList<PeriodoAusencia> Afastamentos { get; init; } = [];
    public IReadOnlyList<Feriado> Feriados { get; init; } = [];
    public IReadOnlyList<VariavelAusente> VariaveisAusentes { get; init; } = [];
    public IReadOnlyList<string> Avisos { get; init; } = [];
}
