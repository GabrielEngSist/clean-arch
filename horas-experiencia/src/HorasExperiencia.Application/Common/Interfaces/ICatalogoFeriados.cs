using HorasExperiencia.Domain.Calendario;
using HorasExperiencia.Domain.Localizacao;

namespace HorasExperiencia.Application.Common.Interfaces;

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
