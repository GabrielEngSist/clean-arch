namespace Dev.Time.Tracker.Contracts;

public sealed class PeriodoRequest
{
    public DateOnly Inicio { get; set; }
    public DateOnly Fim { get; set; }
    public string? Motivo { get; set; }
}

public sealed class FeriadoRequest
{
    public DateOnly Data { get; set; }
    public string Nome { get; set; } = "Feriado informado";
}

public sealed class CalcularHorasRequest
{
    public DateOnly? DataInicial { get; set; }
    public DateOnly? DataFinal { get; set; }
    public string? Local { get; set; }
    public string? Cidade { get; set; }
    public string? Estado { get; set; }
    public string? Pais { get; set; }
    public decimal? HorasDiarias { get; set; }
    public string? DiasDaSemana { get; set; }
    public List<string>? DiasDaSemanaLista { get; set; }
    public decimal? PercentualProdutivo { get; set; }
    public decimal? PercentualAtividadePrincipal { get; set; }
    public decimal? HorasExtras { get; set; }
    public string? PeriodicidadeHorasExtras { get; set; }
    public decimal? DiasDeFeriasPorAno { get; set; }
    public List<PeriodoRequest>? PeriodosDeFerias { get; set; }
    public List<PeriodoRequest>? Afastamentos { get; set; }
    public bool IncluirPontosFacultativos { get; set; } = true;
    public List<FeriadoRequest>? FeriadosAdicionais { get; set; }
    public decimal? RankingN { get; set; }
    public decimal? RankingP { get; set; }
    public decimal? XpPorHora { get; set; }
}
