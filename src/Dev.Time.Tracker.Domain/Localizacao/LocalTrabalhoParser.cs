namespace Dev.Time.Tracker.Domain.Localizacao;

public sealed record ResultadoLocal(LocalTrabalho? Local, IReadOnlyList<string> Avisos);

public static class LocalTrabalhoParser
{
    public static ResultadoLocal Interpretar(string? textoLivre, string? cidade, string? estado, string? pais)
    {
        var avisos = new List<string>();
        var cidadeFinal = cidade?.Trim();
        var estadoFinal = estado?.Trim();
        var paisFinal = pais?.Trim();

        if (!string.IsNullOrWhiteSpace(textoLivre))
        {
            var partes = textoLivre
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

            if (partes.Length >= 1 && string.IsNullOrWhiteSpace(cidadeFinal))
            {
                cidadeFinal = partes[0];
            }

            if (partes.Length >= 2 && string.IsNullOrWhiteSpace(estadoFinal))
            {
                estadoFinal = partes[1];
            }

            if (partes.Length >= 3 && string.IsNullOrWhiteSpace(paisFinal))
            {
                paisFinal = string.Join(", ", partes.Skip(2));
            }
            else if (partes.Length == 2 && string.IsNullOrWhiteSpace(paisFinal))
            {
                avisos.Add("O local foi informado com dois campos. Interpretei como cidade e estado/UF; o país não foi informado.");
            }
        }

        if (string.IsNullOrWhiteSpace(cidadeFinal) &&
            string.IsNullOrWhiteSpace(estadoFinal) &&
            string.IsNullOrWhiteSpace(paisFinal))
        {
            return new ResultadoLocal(null, avisos);
        }

        var codigoPais = CatalogoGeografico.CodigoPais(paisFinal);
        if (!string.IsNullOrWhiteSpace(paisFinal) && codigoPais is null)
        {
            avisos.Add($"Não foi possível mapear o país '{paisFinal}' para um código ISO. Feriados nacionais externos podem ficar incompletos.");
        }

        string? uf = null;
        if (codigoPais is "BR" || (codigoPais is null && CatalogoGeografico.UfBrasil(estadoFinal) is not null))
        {
            uf = CatalogoGeografico.UfBrasil(estadoFinal);
            if (estadoFinal is not null && uf is null)
            {
                avisos.Add($"Não foi possível mapear o estado '{estadoFinal}' para uma UF brasileira. Feriados estaduais não serão aplicados automaticamente.");
            }

            codigoPais ??= "BR";
            paisFinal ??= "Brasil";
        }

        var local = new LocalTrabalho(cidadeFinal, estadoFinal, paisFinal, codigoPais, uf);
        return new ResultadoLocal(local, avisos);
    }
}
