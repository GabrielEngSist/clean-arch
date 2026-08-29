using Dev.Time.Tracker.Domain.Calendario;
using Dev.Time.Tracker.Domain.Localizacao;

namespace Dev.Time.Tracker.Application.Common.Interfaces;

public sealed record ConsultaFeriados(
    IReadOnlyList<Feriado> Feriados,
    IReadOnlyList<string> Avisos,
    bool FeriadosNacionaisCobertos,
    bool FeriadosEstaduaisCobertos,
    bool FeriadosMunicipaisCobertos);

public interface ICatalogoFeriados
{
    Task<ConsultaFeriados> ConsultarAsync(
        LocalTrabalho? local,
        DateOnly inicio,
        DateOnly fim,
        bool incluirPontosFacultativos,
        IReadOnlyList<Feriado> extras,
        CancellationToken cancellationToken);
}
