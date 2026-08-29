using Dev.Time.Tracker.Domain.Jornada;
using Dev.Time.Tracker.Domain.Localizacao;

namespace Dev.Time.Tracker.UnitTests;

public class ParserTests
{
    [Fact]
    public void Interpreta_jornada_segunda_a_sexta()
    {
        var dias = DiasDaSemanaParser.Interpretar("seg a sex", null);

        Assert.NotNull(dias);
        Assert.Equal(5, dias.Count);
        Assert.Contains(DayOfWeek.Monday, dias);
        Assert.Contains(DayOfWeek.Friday, dias);
        Assert.DoesNotContain(DayOfWeek.Saturday, dias);
    }

    [Fact]
    public void Interpreta_dias_uteis()
    {
        var dias = DiasDaSemanaParser.Interpretar("dias úteis", null);
        Assert.Equal(5, dias!.Count);
    }

    [Fact]
    public void Interpreta_local_brasileiro()
    {
        var resultado = LocalTrabalhoParser.Interpretar("São Paulo, SP, Brasil", null, null, null);

        Assert.NotNull(resultado.Local);
        Assert.Equal("BR", resultado.Local.CodigoPais);
        Assert.Equal("SP", resultado.Local.Uf);
        Assert.Equal("São Paulo", resultado.Local.Cidade);
    }
}
