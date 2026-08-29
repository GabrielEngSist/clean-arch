using Dev.Time.Tracker.Domain.Calendario;

namespace Dev.Time.Tracker.UnitTests;

public class PascoaTests
{
    [Theory]
    [InlineData(2024, 3, 31)]
    [InlineData(2025, 4, 20)]
    [InlineData(2026, 4, 5)]
    [InlineData(2023, 4, 9)]
    public void Calcula_pascoa_gregoriana(int ano, int mes, int dia)
    {
        Assert.Equal(new DateOnly(ano, mes, dia), Pascoa.Em(ano));
    }

    [Fact]
    public void Carnaval_e_corpus_christi_2024()
    {
        Assert.Equal(new DateOnly(2024, 2, 12), Pascoa.SegundaCarnaval(2024));
        Assert.Equal(new DateOnly(2024, 2, 13), Pascoa.TercaCarnaval(2024));
        Assert.Equal(new DateOnly(2024, 3, 29), Pascoa.SextaSanta(2024));
        Assert.Equal(new DateOnly(2024, 5, 30), Pascoa.CorpusChristi(2024));
    }
}
