namespace Dev.Time.Tracker.Domain.Calculo;

public sealed record PeriodoAusencia(DateOnly Inicio, DateOnly Fim, string? Motivo)
{
    public bool Contem(DateOnly data) => data >= Inicio && data <= Fim;

    public int DiasCorridos => Fim.DayNumber - Inicio.DayNumber + 1;
}
