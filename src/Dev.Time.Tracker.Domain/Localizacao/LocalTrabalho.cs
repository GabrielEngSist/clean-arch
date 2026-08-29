namespace Dev.Time.Tracker.Domain.Localizacao;

public sealed record LocalTrabalho(
    string? Cidade,
    string? Estado,
    string? Pais,
    string? CodigoPais,
    string? Uf);
