namespace Dev.Time.Tracker.Domain.Calendario;

public sealed record Feriado(
    DateOnly Data,
    string Nome,
    AbrangenciaFeriado Abrangencia,
    string? Uf = null,
    string? Cidade = null,
    bool Facultativo = false);
