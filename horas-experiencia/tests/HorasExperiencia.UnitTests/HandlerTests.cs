using HorasExperiencia.Application.CalcularHoras;
using HorasExperiencia.Application.Common.Interfaces;
using HorasExperiencia.Domain.Calendario;

namespace HorasExperiencia.UnitTests;

public class HandlerTests
{
    [Fact]
    public async Task Lista_variaveis_ausentes_sem_inventar_valores()
    {
        var handler = new CalcularHorasExperienciaHandler(new CatalogoVazio());

        var resultado = await handler.Handle(new CalcularHorasExperienciaQuery
        {
            DataInicial = new DateOnly(2024, 1, 1),
            DataFinal = new DateOnly(2024, 1, 31),
            DiasDaSemana = "seg-sex",
            HorasDiarias = 8
        }, CancellationToken.None);

        Assert.Contains(resultado.VariaveisAusentes, v => v.Nome == "Local de trabalho");
        Assert.Contains(resultado.VariaveisAusentes, v => v.Nome == "Percentual produtivo");
        Assert.Contains(resultado.VariaveisAusentes, v => v.Nome == "Horas extras");
        Assert.Contains(resultado.VariaveisAusentes, v => v.Nome == "Férias");
        Assert.Null(resultado.Totais.TotalHorasExtras);
        Assert.Null(resultado.Totais.TotalHorasProdutivas);
        Assert.True(resultado.Totais.TotalHorasNormais > 0);
    }

    [Fact]
    public async Task Recusa_datas_invertidas()
    {
        var handler = new CalcularHorasExperienciaHandler(new CatalogoVazio());

        await Assert.ThrowsAsync<ArgumentException>(() => handler.Handle(new CalcularHorasExperienciaQuery
        {
            DataInicial = new DateOnly(2024, 12, 31),
            DataFinal = new DateOnly(2024, 1, 1)
        }, CancellationToken.None));
    }

    private sealed class CatalogoVazio : ICatalogoFeriados
    {
        public Task<ConsultaFeriados> ConsultarAsync(
            Domain.Localizacao.LocalTrabalho? local,
            DateOnly inicio,
            DateOnly fim,
            bool incluirPontosFacultativos,
            IReadOnlyList<Feriado> extras,
            CancellationToken cancellationToken)
            => Task.FromResult(new ConsultaFeriados([], [], false, false, false));
    }
}
