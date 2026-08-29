namespace Dev.Time.Tracker.Domain.Calculo;

public sealed record VariavelAusente(
    string Nome,
    string Descricao,
    string? Impacto,
    string? FormulaParametrizada);
